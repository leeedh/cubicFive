
# 🎲 Cubic Five: Integrated Data Architecture Design (v1.0)

본 문서는 5x5x5 입체 오목 게임의 무결성, 실시간 복구, 리플레이 시스템을 위한 통합 데이터 설계서입니다.

---

## 1. Database Infrastructure
* **Main Storage:** PostgreSQL (정형 데이터 및 트랜잭션 보장)
* **Real-time/Cache:** Redis (매칭 큐 및 세션별 턴 상태 관리)
* **Logic Summary:** * 유저 및 게임 결과는 RDB에 저장.
    * 125개의 보드 좌표 상태는 PostgreSQL 배열(`int[]`)을 사용하여 스냅샷 관리.

---

## 2. Entity Relationship & Schema (DDL)



```sql
-- 1. 유저 프로필 및 랭킹 통계
CREATE TABLE users (
    user_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    nickname VARCHAR(50) UNIQUE NOT NULL,
    elo_rating INTEGER DEFAULT 1000,
    wins INTEGER DEFAULT 0,
    losses INTEGER DEFAULT 0,
    draws INTEGER DEFAULT 0,
    last_login_at TIMESTAMP WITH TIME ZONE,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW()
);

-- 2. 게임 세션 (대전 방 정보)
CREATE TABLE game_sessions (
    game_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    black_player_id UUID REFERENCES users(user_id),
    white_player_id UUID REFERENCES users(user_id),
    status VARCHAR(20) DEFAULT 'WAITING', -- WAITING, PLAYING, FINISHED, CANCELLED
    winner_id UUID REFERENCES users(user_id),
    game_mode VARCHAR(10) NOT NULL, -- 'PVP', 'AI', 'LOCAL'
    started_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    ended_at TIMESTAMP WITH TIME ZONE
);

-- 3. 보드판 실시간 상태 스냅샷 (복구용)
-- 125개 격자: index = x + (y * 5) + (z * 25)
-- 값: 0(빈칸), 1(흑), 2(백)
CREATE TABLE game_states (
    game_id UUID PRIMARY KEY REFERENCES game_sessions(game_id),
    current_turn_color VARCHAR(5) NOT NULL, -- 'BLACK', 'WHITE'
    board_data INTEGER[] NOT NULL CHECK (array_length(board_data, 1) = 125),
    last_move_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    turn_count INTEGER DEFAULT 0
);

-- 4. 무브 로그 (리플레이 및 한 수 물리기용)
CREATE TABLE move_logs (
    move_id BIGSERIAL PRIMARY KEY,
    game_id UUID REFERENCES game_sessions(game_id),
    player_id UUID REFERENCES users(user_id),
    turn_no INTEGER NOT NULL,
    pos_x SMALLINT NOT NULL CHECK (pos_x BETWEEN 0 AND 4),
    pos_y SMALLINT NOT NULL CHECK (pos_y BETWEEN 0 AND 4),
    pos_z SMALLINT NOT NULL CHECK (pos_z BETWEEN 0 AND 4),
    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    UNIQUE(game_id, turn_no)
);

-- 성능 인덱싱
CREATE INDEX idx_move_logs_game_id ON move_logs(game_id);
CREATE INDEX idx_users_elo_ranking ON users(elo_rating DESC);

```

---

## 3. Data Interaction & Business Logic

### 3.1 3D 좌표 직렬화 공식

* **Input:**  ()
* **DB Array Index:**  (SQL 배열은 1번부터 시작)

### 3.2 핵심 CRUD: 턴 종료 및 착수 트랜잭션

```sql
-- 유저가 (2, 2, 2)에 착수했을 때의 원자적 처리
BEGIN;

-- 1. 무브 로그 삽입 (중복 턴 방지 포함)
INSERT INTO move_logs (game_id, player_id, turn_no, pos_x, pos_y, pos_z)
VALUES ('game-uuid', 'user-uuid', 15, 2, 2, 2);

-- 2. 보드 상태 스냅샷 업데이트
-- (2,2,2)는 index 62이며, SQL 배열에서는 63번째 요소
UPDATE game_states 
SET board_data[63] = 1, -- 1: 흑, 2: 백
    current_turn_color = 'WHITE',
    turn_count = turn_count + 1,
    last_move_at = NOW()
WHERE game_id = 'game-uuid';

COMMIT;

```

---

## 4. Operational Strategy (Exception & Security)

### 4.1 실시간 복구 (Resumption)

* **Scenario:** 클라이언트 앱 종료 후 재진입.
* **Logic:** `game_id`로 `game_states` 조회 -> `board_data` 배열을 클라이언트에 전송 -> 클라이언트는 해당 배열을 순회하며  공간에 오브젝트 재배치.

### 4.2 예외 처리 (Exception Handling)

* **턴 타임아웃:** 백엔드 워커가 `last_move_at`이 현재 시간보다 30초 이전인 'PLAYING' 상태의 게임을 감시하여 강제 종료 처리.
* **무결성 검사:** `move_logs`에 해당 좌표가 이미 존재하는지 서버 사이드에서 `board_data[index]`가 0인지 반드시 확인 후 트랜잭션 실행.

### 4.3 데이터 확장성 (Scalability)

* **로그 분리:** 대전 기록이 1,000만 건을 초과할 경우 `move_logs`를 연도/월 단위로 **Table Partitioning** 하거나, 종료된 게임의 로그는 NoSQL(MongoDB)로 이관하여 압축 저장.

```

---

```