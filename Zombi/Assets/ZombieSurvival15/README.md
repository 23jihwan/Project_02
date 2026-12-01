# 15일 — 좀비 서바이벌 (Unity 버전)

해 질 녘 폐허 도시를 위에서 내려다보는 아트, 세로 **480x854** 화면 비율로, 게임의 화면마다 **별도의 씬**이 있고 각 씬 안에 오브젝트가 직접 배치되어 있는 버전입니다.

| 씬 | 내용 |
|---|---|
| `Title` | 시작 화면. 배경 맵, 좀비·물자 장식, 조작법 카드, 생존 시작 버튼 |
| `Game` | 필드. 맵 장식, 플레이어, **맵에 미리 놓인 물자 46개**, 물자 재생성 위치 60곳, HUD, 줍기 버튼, 일시정지 화면 |
| `Camp` | 거점·상인. 모닥불 배경, 상태 표시, 정비 카드 3장, 장비 강화 카드 4장, 물물교환 카드 3장, 다음 날 버튼 |
| `GameOver` | 사망 화면. 좀비에 둘러싸인 배경, 기록, 다시 하기·처음으로 버튼 |
| `Ending` | 구조 성공 화면. 헬기 착륙장 배경, 기록, 버튼 |

흐름: Title → Game(1일차) → Camp → Game(2일차) → Camp → … → Game(15일차) → Ending
(도중에 죽으면 GameOver). 날짜·하트·배낭·장비는 씬이 바뀌어도 유지됩니다.

각 씬의 모든 오브젝트가 Hierarchy에 보이고, 인스펙터에서 위치·색·크기·글자·버튼 OnClick을 직접 고칠 수 있습니다.
실행 중에 생기는 것은 좀비, 재생성되는 물자, 피격 효과, 떠오르는 글자뿐입니다.

## 설치 방법

1. Unity Hub에서 새 프로젝트를 만듭니다.
   - 버전: Unity 2021.3 LTS 이상 (2022 LTS, Unity 6 모두 가능)
   - 템플릿: **2D (Built-In Render Pipeline)** 권장. **Universal 2D**도 동작합니다.
2. 이 압축 파일 안의 `ZombieSurvival15` 폴더를 프로젝트의 `Assets` 폴더 바로 안에 넣습니다.
   (이전 버전을 넣어 둔 적이 있다면 기존 `ZombieSurvival15` 폴더를 먼저 지우세요.)
3. 스크립트 컴파일이 끝나면 **자동으로** 씬·프리팹·스프라이트가 만들어지고
   "준비 완료" 창이 뜹니다. Title 씬이 열린 상태에서 **Play**를 누르면 됩니다.
   - 자동으로 안 만들어지면 상단 메뉴 **ZS15 > 씬 다시 만들기**를 누르세요.

## 만들어지는 것

```
Assets/ZombieSurvival15/
├─ Scenes/
│  ├─ Title.unity
│  ├─ Game.unity
│  ├─ Camp.unity
│  ├─ GameOver.unity
│  └─ Ending.unity
├─ Prefabs/
│  ├─ Zombie_walker / Zombie_runner / Zombie_tank.prefab
│  └─ Item_Food / Water / Med / Scrap / Ammo.prefab
├─ Sprites/            모든 그래픽 PNG — 원하는 그림으로 바꿔 넣어도 됩니다
├─ Resources/          스프라이트 목록, 한글 폰트
├─ Scripts/            게임 코드
└─ Editor/ZS15Builder.cs   씬 생성기
```

Build Settings에 다섯 씬이 Title부터 순서대로 자동 등록되고,
Player Settings는 세로 고정 + 기본 창 크기 480x854로 설정됩니다.

## 화면 비율 480x854

- Game 뷰 해상도는 자동으로 480x854로 맞춰집니다. (안 되면 메뉴 **ZS15 > Game 뷰를 480x854로 맞추기**,
  그래도 안 되면 Game 뷰 상단 해상도 목록의 + 버튼으로 480x854를 직접 추가)
- 실제 기기 화면이 더 길거나 넓으면 비율을 유지한 채 남는 부분을 어두운 띠(레터박스)로 채웁니다.
  `Main Camera`의 `AspectKeeper` 컴포넌트가 담당합니다.
- UI 캔버스는 기준 해상도 480x854로 설정되어 있어서, 인스펙터의 좌표가 곧 화면 픽셀 좌표입니다.

## 씬에서 직접 고칠 수 있는 것

| 오브젝트 | 내용 |
|---|---|
| `Game > World > Decor` | 맵의 자동차·상자·잔해. 옮기거나 지우거나 복제해도 됩니다 |
| `Game > World > Supplies` | 하루가 시작될 때 맵에 놓여 있는 물자. Prefabs의 Item을 끌어다 놓으면 추가됩니다 (날이 갈수록 일부만 남음) |
| `Game > World > Supply Spawn Points` | 물자가 다시 생기는 위치 (씬 뷰에 주황색 원으로 표시) |
| `Game > World > Player` | 플레이어 모양과 시작 위치 |
| `Game > Canvas > HUD / Pick Button / Pause Overlay` | 상단 정보, 줍기 버튼, 일시정지 화면 |
| `Camp > Canvas > Camp Panel` | 거점 화면의 모든 카드. 글자와 버튼 상태는 그날의 배낭·장비에 맞춰 바뀝니다 |
| `GameOver`, `Ending` | 결과 화면 |
| `Prefabs/*` | 좀비와 물자의 모양 |
| `Scripts/GameData.cs` | 하루 길이, 좀비 능력치, 장비 강화 비용, 상인 교환 목록 등 **모든 밸런스 수치** |

어느 씬에서 바로 Play를 눌러도 1일차 상태로 시작되므로 씬별로 따로 테스트할 수 있습니다.

**주의:** 메뉴 **ZS15 > 씬 다시 만들기**를 누르면 씬과 프리팹이 처음 상태로 덮어써집니다.
씬을 직접 고친 뒤에는 누르지 마세요.

## 그림 교체하기

모든 그래픽은 `Sprites` 폴더에 PNG로 들어 있습니다. **같은 파일 이름으로 덮어쓰면** 게임 전체에 바로 반영됩니다.

- 그림 크기(해상도)는 자유입니다. 씬의 오브젝트에 붙은 `SpriteFit` 컴포넌트가 게임 속 크기를 그대로 유지해 줍니다.
  게임 속 크기를 바꾸고 싶으면 해당 오브젝트(또는 프리팹)의 `SpriteFit > Size` 값을 고치세요.
- 캐릭터(`player`, `z_*`)는 **오른쪽을 바라보는 위에서 본 모습**으로 그려 주세요. 게임이 이동 방향으로 회전시킵니다.
- 배경은 투명(PNG 알파)으로 저장하세요. `ground`만 예외로 빈틈 없이 이어지는 타일 그림이어야 합니다.
- 자동차(`car`)는 흰색 계열로 그리면 씬에서 차마다 다른 색이 입혀집니다.

| 파일 | 내용 |
|---|---|
| `player.png` | 플레이어 |
| `z_walker.png`, `z_runner.png`, `z_tank.png` | 걷는 좀비, 빠른 좀비, 거대 좀비 |
| `i_food`, `i_water`, `i_med`, `i_scrap`, `i_ammo` | 통조림, 생수, 구급약, 고철, 탄약 (맵과 UI 공용) |
| `ground.png` | 바닥 타일 (반복) |
| `grass`, `puddle`, `tree`, `car`, `crate`, `barrel`, `debris`, `blood` | 맵 장식 |
| `heart`, `heart_empty`, `shield`, `skull`, `sun`, `moon`, `pause`, `speaker`, `speaker_off` | UI 아이콘 |
| `loot`, `muzzle`, `night`, `vignette` | 물자 빛, 총구 불꽃, 밤(손전등) 덮개, 위험 화면 효과 |
| `ui_rr.png` | 모든 UI 패널·버튼 배경 (9-slice 테두리 20px) |

UI 색상은 `Scripts/GameData.cs`의 "색상 팔레트" 부분에서 한 번에 바꿀 수 있습니다.

## 조작

- 터치/마우스: 화면 왼쪽 아래를 누른 채 끌면 가상 스틱, 좀비를 탭하면 공격, 오른쪽 아래 버튼으로 줍기
- 키보드: WASD/방향키 이동, E 또는 스페이스 줍기, Esc 일시정지

## 휴대폰으로 빌드하기

File > Build Settings(Unity 6은 Build Profiles)에서 Android 또는 iOS를 선택하고 Switch Platform 후 Build.
세로 화면 설정은 이미 되어 있습니다.

## 폰트

나눔고딕, 검은고딕(Black Han Sans) — SIL Open Font License. 상업적 사용 가능.
