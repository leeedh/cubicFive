# 🛠 Tech Spec: Cubic Five (Unity/Mobile)

## 1. Tech Stack Recommendation

* **Engine:** **Unity 6 (or 2022.3 LTS)** - 모바일 멀티 플랫폼 대응 및 3D 물리/터치 이벤트 처리에 최적.
* **Graphics:** **URP (Universal Render Pipeline)** - 모바일 저사양 기기에서도 드로우콜을 줄이고 X-Ray(반투명) 효과 구현에 유리.
* **Networking:** **Photon Fusion 2** (턴제 이벤트 방식 추천) 혹은 **Mirror** - 턴 베이스 게임이므로 상태 동기화가 간편한 솔루션 채택.
* **Storage:** **Unity Gaming Services (Remote Config/Cloud Save)** - 초기 MVP 단계에서 백엔드 구축 비용 절감.

## 2. Project Architecture & Folder Structure

```text
Assets/
├── _Scripts/
│   ├── Core/
│   │   ├── BoardManager.cs (125개 데이터 상태 관리 및 Win-Check)
│   │   ├── GameState.cs (FSM: Ready, Play, Win, Pause)
│   │   └── CoordinateConverter.cs (x,y,z <-> Index 변환 로직)
│   ├── Input/
│   │   ├── CameraController.cs (Orbit/Zoom 조작)
│   │   └── InteractionHandler.cs (터치 스냅 및 선택 확인)
│   ├── Network/
│   │   └── NetworkManager.cs (세션 및 턴 데이터 송수신)
│   └── UI/
│       ├── HUDManager.cs (레이어 뷰, 턴 표시)
│       └── UILayerSlice.cs (특정 Y축 단면 보기 제어)
├── Prefabs/
│   ├── Stone_Black.prefab (GPU Instancing 활성화)
│   ├── Stone_White.prefab
│   └── Ghost_Stone.prefab (착수 가이드용)
└── Materials/
    ├── M_Stone.mat
    └── M_TransparentGrid.mat (X-Ray 모드용 ShaderGraph)

```

## 3. Core Logic: 3D Win-Check Algorithm

단순 반복문보다 성능이 우수하고 Cursor가 코드를 생성하기 좋도록 **방향 벡터 기반 알고리즘**을 사용합니다.

```csharp
// Pseudo-code for Win-Check
public bool CheckWin(int lastX, int lastY, int lastZ, int playerValue) {
    // 13개 방향 벡터 (x, y, z 순서)
    Vector3Int[] directions = {
        new Vector3Int(1,0,0), new Vector3Int(0,1,0), new Vector3Int(0,0,1), // 가로, 세로, 높이
        new Vector3Int(1,1,0), new Vector3Int(1,-1,0), // XY 대각선
        new Vector3Int(1,0,1), new Vector3Int(1,0,-1), // XZ 대각선
        new Vector3Int(0,1,1), new Vector3Int(0,1,-1), // YZ 대각선
        new Vector3Int(1,1,1), new Vector3Int(1,1,-1), new Vector3Int(1,-1,1), new Vector3Int(-1,1,1) // 공간 대각선
    };

    foreach (var dir in directions) {
        if (CountContinuous(lastX, lastY, lastZ, dir, playerValue) >= 5) return true;
    }
    return false;
}

```

## 4. Step-by-Step Implementation Guide

1. **Step 1 (Environment):** Unity URP 프로젝트 설정 및 5x5x5 그리드 시각화 (Gizmos 또는 LineRenderer).
2. **Step 2 (Data):** `int[125]` 배열 기반의 데이터 구조 및 좌표 변환 유틸리티 클래스 작성.
3. **Step 3 (Interaction):** 마우스/터치 레이캐스트를 통한 그리드 스냅 및 'Confirm' UI 시스템 구축.
4. **Step 4 (Logic):** 13방향 승리 판정 알고리즘 구현 및 테스트 케이스 검증.
5. **Step 5 (UI/UX):** 레이어별 보기(Y-Slice) 기능 및 X-Ray 셰이더 적용.

---

## 5. Prompts for AI (Cursor/Claude)

### Prompt A: 기본 아키텍처 및 보드 시스템 생성

> **Copy this to Cursor Composer:**
> "Unity에서 5x5x5 3D 오목을 개발하려고 해. 1차원으로 선언된 `int[125]` 배열을 사용하여 보드 상태를 관리하는 `BoardManager.cs`를 작성해줘.
> 1. `(x, y, z)` 좌표를 인덱스 `x + 5y + 25z`로 변환하는 static 함수 포함.
> 2. 특정 좌표에 돌을 놓았을 때 13가지 방향 벡터를 검사하여 5목이 완성되었는지 판별하는 `CheckWin` 함수 구현.
> 3. 주석을 상세히 달고, Unity 6 표준을 따라줘."
> 
> 

### Prompt B: 모바일 Orbit 카메라 시스템

> **Copy this to Cursor Composer:**
> "Unity에서 5x5x5 보드를 중심으로 회전하는 모바일 Orbit 카메라 스크립트를 작성해줘.
> 1. 한 손 드래그로 회전, 두 손 핀치로 줌인/아웃 지원.
> 2. 보드 중앙 `(2, 2, 2)`를 타겟으로 고정.
> 3. 회전 시 관성이 느껴지도록 가속도/감속도 로직 포함."
> 
> 

### Prompt C: X-Ray 및 레이어 시각화 제어

> **Copy this to Cursor Composer:**
> "3D 오목에서 특정 층(Layer)의 가시성을 조절하는 기능을 만들 거야.
> 1. 유저가 슬라이더를 조절하면 특정 Y 좌표에 있는 돌만 강조하고, 나머지 층의 돌들은 투명도가 0.2인 Shader로 변경하는 기능.
> 2. `List<GameObject> allStones`를 관리하며 인덱스에 따라 Material을 교체하거나 _Color의 Alpha값을 변경하는 로직 작성."
> 
> 

---

## 💡 Tech Leader's Advice (성능 및 UX 팁)

* **DrawCall Optimization:** 125개의 돌은 동일한 Mesh와 Material을 사용하므로, 반드시 Material에서 **"Enable GPU Instancing"**을 체크하세요.
* **Raycast Optimization:** 매 프레임 레이캐스트를 쏘지 말고, 화면 드래그가 멈추거나 터치 다운 이벤트가 발생했을 때만 계산하세요.
* **UX Tip:** 모바일에서는 손가락이 화면을 가리기 때문에 선택한 좌표를 화면 상단 UI에 `(X:2, Y:1, Z:4)`와 같이 텍스트로 중복 표시해 주는 것이 친절합니다.

---
