# 📦 [Design Guide] CubicFive - Basic Version (Modern Minimalist)

## 1. Visual Concept & Moodboard

> **Theme:** "Modern Studio Zen" - 프리미엄 물리 보드게임을 디지털로 옮긴 듯한 정갈하고 깨끗한 스타일.

* **Atmosphere:** 화이트 스튜디오 조명, 부드러운 그림자, 고밀도 세라믹 질감.
* **Color Palette:**
* **Background:** `#F2F2F7` (System Light Gray) - 시력 보호와 집중력을 위한 미색.
* **Player 1 (Black):** `#1C1C1E` (Obsidian) - 매트한 무광 검정.
* **Player 2 (White):** `#FFFFFF` (Ceramic) - 은은한 광택이 있는 화이트.
* **Accent/UI:** `#007AFF` (Electric Blue) - 상호작용 및 선택 강조.
* **Grid:** `#C7C7CC` (Silver Gray) - 가느다란 메탈릭 라인.



---

## 2. UI/UX Wireframe (Text-based)

### **Layout Structure (Mobile Portrait)**

* **Top Area:** * 좌/우측에 유저 프로필과 턴 인디케이터 배치.
* 중앙에 샌드글래스(Timer) UI.


* **Main Canvas (Center):** *  3D 그리드 보드.
* 기본 시점: **Isometric 45° View.**


* **Right Side (Layer Control):** * **Slice Slider:** 1~5층을 수직으로 탐색하는 투명 슬라이더.
* 특정 층 선택 시 해당 층만 활성화(Focus), 나머지는 20% 투명도 처리.


* **Bottom Area:**
* **Primary Button:** [Confirm Move] (하단 중앙, 가장 큰 원형 버튼).
* **Secondary Buttons:** [Undo], [Reset View], [Hint] (라인 아이콘 형태).



---

## 3. Essential Asset List

### **3D Assets**

* **The Grid:** 0.05 두께의 가느다란 실버 메탈릭 와이어 프레임.
* **Stones:** 흑돌(무광 플라스틱 질감) / 백돌(유광 세라믹 질감).
* **Selection Marker:** 선택된 좌표를 감싸는 파란색 홀로그램 링.

### **2D UI Sources**

* **Icons:** 2pt 선 굵기의 Minimalist Line Icon Set.
* **Typography:** 'Inter' 또는 'Apple SD Gothic Neo' (Medium/Bold 사용).

---

## 4. Prompts for Visual Assets

### **[Midjourney / DALL-E 3]**

* **In-game Scene:** > `High-end 3D board game mockup, 5x5x5 grid made of thin silver wires, obsidian black and ceramic white spheres, soft studio lighting, clean light gray background, premium mobile game UI design, minimalist aesthetic, 8k resolution, photorealistic --ar 9:16`
* **UI Icon Set:** > `Minimalist mobile game icon set, thin blue lines, "undo", "camera reset", "hint", "settings", flat vector style, isolated on white background, professional UI kit --v 6.0`

---

## 5. Developer Handoff (Tech Spec)

* **Lighting & Shader:** * **MatCap Shader**를 사용하여 라이팅 연산 최적화.
* 모든 돌 하단에 **Blob Shadow**를 생성하여 축 높이 시인성 확보.


* **Interaction Logic:**
* **Smart Snapping:** 터치 지점에서 가장 가까운 노드로 돌이 자석처럼 붙는 연출 (Lerp 이동).
* **Haptic Feedback:** 노드에 돌이 붙을 때와 착수 확정 시 미세한 진동 발생.


* **Transitions:**
* 층 전환(Slice Change) 시 선택되지 않은 층이 부드럽게 페이드아웃(Alpha Blending)되는 연출.
* 승리 시 5개의 돌을 잇는 파란색 광선(Line Glow) 이펙트 발생.



---

