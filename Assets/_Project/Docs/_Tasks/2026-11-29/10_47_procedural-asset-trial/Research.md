# Research — 코드로 만드는 에셋 시험 (스킬 아이콘 · UI/공격 사운드 · 메테오 VFX)

## 이 문서는 무엇인가

지금까지 이 프로젝트의 그림 · 소리 · 이펙트는 사람이 AI 도구에 부탁해서 만들었다. 이펙트(VFX)와 효과음(SFX)은 Unity 안의 AI 도우미(Unity AI Assistant)로, UI 그림은 바깥 이미지 AI로 만들었다. 그런데 Unity AI 크레딧이 떨어져 이펙트 제작이 멈춰 있고, 스킬 버튼 아이콘 · UI 효과음 · 유닛 공격음 대부분도 아직 없다.

사용자는 다른 2D 프로젝트에서 Claude가 **프로그램 코드로 직접 그림과 소리를 만들어 낸 결과물**이 꽤 괜찮았다고 했다. 그래서 이 클라우드 작업 환경에서도 같은 방식(절차적 생성 — 그림을 붓으로 그리는 대신 계산식으로 픽셀을 찍고, 녹음 대신 계산식으로 소리 파형을 만든다)으로 쓸 만한 에셋이 나오는지 **시험**해 보려 한다. 잘 되면 다른 AI를 따로 쓸 필요가 없어진다.

시험 대상은 사용자가 고른 세 가지다(2026-11-29 이 세션 결정).

1. **스킬 버튼 아이콘** — 샘플 2~3개를 먼저 만들고, 품질을 본 뒤 나머지를 정한다.
2. **사운드** — 샘플 먼저: UI 버튼 클릭 1개 + 유닛 공격음 1~2개.
3. **메테오 이펙트** — 바닥 예고(`vfx_meteor_warning`)와 착탄 폭발(`vfx_meteor_impact`)을 새로 만들고, 이미 있는 떨어지는 운석 몸체(`vfx_meteor_body.prefab`)는 규격에 맞는지 **점검해 보고만** 한다.

이 문서는 그 시험을 계획하기 전에 **지금 사실이 어떤지**를 모은 조사다. 무엇을 어떻게 만들지, 만든 것을 어디에 둘지는 다음 단계(Plan)에서 사용자와 정한다.

> 근거 표기: 모든 사실에는 파일 경로 · 명령 · 커밋을 붙였다. 메인 세션이 이 세션에서 직접 실행해 확인한 환경 사실은 「메인 세션 확인」으로 표시했다. 확인하지 못한 것은 **미확인**, 추론은 **추정**이라고 적었다.

---

## 1. 작업 환경 — 무엇으로 만들 수 있나

### 1-1. 확인된 도구

| 분야 | 있음 | 없음 | 근거 |
|---|---|---|---|
| Unity 에디터 | Unity 6000.3.5f2 (`/opt/unity/6000.3.5f2/Editor/Unity`), 라이선스 활성 | — | 메인 세션 확인 · 문서 담당 `ls` 재확인 |
| Unity 실행 방식 | batchmode로 프로젝트 사본(scratchpad)을 열어 C# 컴파일 오류 0건(`error CS` 0건), 빌드 메서드 실행됨 | 안드로이드 빌드: Gradle 단계에서 `com.android.application 8.10.0` 플러그인 해석 실패. 원인은 **추정**(Unity가 Gradle에 프록시 설정 `JAVA_TOOL_OPTIONS`를 넘기지 않음) — 이번 작업 범위 밖 | 메인 세션 확인 |
| 이미지 | Python 3 + Pillow 13.0 + numpy 2.5, ImageMagick `convert` | Inkscape · rsvg-convert · Blender · GIMP · cairo · scipy | 메인 세션 확인 · 문서 담당 `python3 -c "import PIL,numpy"` → `13.0.0 2.5.3`, `import scipy` → `ModuleNotFoundError`, `which convert` → `/usr/bin/convert` |
| 소리 | ffmpeg · ffprobe(인코더 pcm_s16le · libvorbis · libmp3lame), numpy로 파형 합성 | sox · fluidsynth · soundfile · scipy | 메인 세션 확인 · `which ffmpeg ffprobe` |
| 화면 렌더 | Mesa 소프트웨어 렌더러(`/usr/lib/x86_64-linux-gnu/dri/swrast_dri.so`) · Xvfb · xdotool | GPU 없음(`/dev/dri` 없음) | 메인 세션 확인 · 문서 담당 `ls` 재확인 |
| Unity AI Assistant | 패키지 `com.unity.ai.assistant` `2.22.0-pre.1` (`Packages/manifest.json` 6행) | 에디터 화면에서 대화로 쓰는 도구라 이 환경의 batchmode에서 Claude가 조작할 수 없다 | 메인 세션 확인 |

### 1-2. 이 환경의 한계 (작업 설계에 영향)

- **이펙트를 화면으로 미리 보는 방법은 아직 없다.** 소프트웨어 렌더러 + Xvfb로 Unity 화면을 캡처하는 방법이 **이론상 가능하다는 추정**만 있고 시도하지 않았다. 그래서 메테오 예고 · 착탄은 「YAML 수치 · 텍스처 측정으로 규격을 맞추는 것」까지는 이 환경에서 확인할 수 있지만, **보기 좋음은 사용자가 Unity에서 봐야 한다**(미확인).
- **소리를 들어 보는 것은 Claude가 할 수 없다.** 파형 수치(길이 · 채널 · 피크 · 체감 크기)는 ffprobe와 numpy로 잴 수 있지만 듣기 품질은 사용자 청취로만 판정된다.
- **그림은 Claude가 PNG를 직접 열어 볼 수 있다**(Read 도구가 이미지를 보여 준다). 다만 기존 UI 그림과 「같은 그림풍」인지는 사용자가 판정한다.
- 기존 UI 그림은 AI 생성 그림풍이다(예: `Assets/_Project/Sprites/UI/Buttons/ui_btn_gold.png` 1024×1024 — 금속 질감 · 보석 · 반짝임, 메인 세션 확인). 코드로 그린 아이콘이 이 풍을 얼마나 따라갈 수 있을지는 **미확인** — 시험의 핵심 질문이다.

---

## 2. 스킬 아이콘

### 2-1. 아이콘이 실제로 쓰이는 자리

아이콘 그림이 게임 화면에 나오는 경로는 **한 곳뿐**이다.

1. 스킬 자산 `SkillDefinition`의 `_icon` 칸 (`Assets/_Project/Scripts/Infrastructure/Config/SkillDefinition.cs` 54~56행, 툴팁 「스킬 버튼에 표시할 아이콘(플레이스홀더 가능, 비워도 됨).」)
2. → `ToSkillData()`가 `SkillData.Icon`으로 넘긴다 (같은 파일 377~379행, `Assets/_Project/Scripts/Application/Skill/SkillData.cs` 33행).
3. → **스킬 건물 패널** `BuildingSkillPanelUI` (`Assets/_Project/Scripts/Presentation/UI/BuildingSkillPanelUI.cs`)이 패널을 열 때 슬롯 1~5의 `_skillSlotIcons[i].sprite`에 넣고, 그림이 있을 때만 Image를 켠다 (196~205행).
   - 화면: 스킬 건물(FlightFacility / MagicSpirit / WillowShrine)을 눌렀을 때 뜨는 스킬 패널 (같은 파일 머리 주석 3행).
   - 씬 배선: 이 컴포넌트는 `Assets/_Project/Scenes/Game.unity`에만 있다(스크립트 GUID `92bf9a3ab905b7a4090f6a0a5cb0fed9` 검색 — 프리팹 0건). `_skillSlotIcons` 5칸 모두 연결돼 있다(Game.unity 해당 컴포넌트 블록). 슬롯 1의 아이콘 오브젝트 이름은 `IconImage`, Image 처음 상태 `m_Enabled: 0` · `m_Sprite: {fileID: 0}` · `m_PreserveAspect: 1`.
- 다른 코드에서 스킬 아이콘을 읽는 곳은 없다 — `Assets/_Project/Scripts`에서 `.Icon` / `_icon` 검색 결과가 위 세 파일뿐이다.
- **지금 슬롯 위의 글자:** 아이콘이 없어서 슬롯마다 스킬 이름 글자(`_skillSlotLabels`, 오브젝트 `SkillTestLabel`)를 띄운다. 코드 주석에 「⚠️ 테스트용 임시 라벨 — 정식 아이콘 도입 시 제거」라고 적혀 있다 (`BuildingSkillPanelUI.cs` 28 · 58 · 65 · 220행 등). 아이콘을 넣은 뒤 이 글자를 없앨지 · 남길지는 코드 변경이라 **이번 시험 범위를 정할 때 결정할 일**이다(아래 7절 Q-3).

### 2-2. 아이콘이 차지하는 칸 크기

- 슬롯 버튼(`Slot1`)은 가로 배치(HorizontalLayoutGroup, 안쪽 여백 좌 60 · 우 60 · 위 20 · 아래 20, 간격 6, 자식 크기 조절 ON)이고, 그 안에서 `IconImage`(유연 너비 6)와 `CostContainer`(유연 너비 4)가 너비를 6:4로 나눈다 (Game.unity 슬롯 1 블록). **[🔴 2026-12-02 정정 — 원문 유지: 「6:4로 나눈다」는 아이콘이 없을 때만 맞다. 스프라이트가 들어가면 Image 희망 너비(1024)가 가용 너비를 넘어 Unity가 유연 비율 대신 「최소 ~ 희망」 비율로 줄이므로 아이콘 칸은 약 84.4px · 중심 −39.7px(왼쪽)이 된다 — game-programmer 조사. 경위 · 해결은 [스킬 아이콘 Task Research 2절 · Plan 15절](../../2026-12-02/04_14_skill-icons-batch/Plan.md)]**
- 화면의 실제 픽셀 크기는 레이아웃이 실행 중 계산하므로 **YAML만으로는 정해지지 않는다(미확인)**. `m_PreserveAspect: 1`이라 정사각 그림은 찌그러지지 않는다.

### 2-3. 제작 규격 (문서 원문)

| 항목 | 규격 | 출처 |
|---|---|---|
| 해상도 | 「**1024 × 1024** — 아이콘, 버튼, 초상화, 패널 전부 동일」 | `Docs/Assets/UIAssetGuide.md` 「절대 규칙」 17행 · `CommonAssetGuide.md` 「해상도」 표 86행 |
| 배경 | 「**투명 (transparent)**」 | `UIAssetGuide.md` 18행 |
| 아이콘 모양 | 「작은 크기(64px 이하)에서도 알아볼 수 있어야 한다. 외곽선이 단순하고 실루엣이 명확한 디자인이 적합하다.」 | `UIAssetGuide.md` 「아이콘」 126~128행 |
| Import | `Texture Type : Sprite (2D and UI)` · `Sprite Mode : Single` · `Pixels Per Unit : 100` · `Filter Mode : Bilinear` · `Compression : ASTC (모바일)` · `Alpha Is Transparency : ON` | `UIAssetGuide.md` 「Unity Sprite Import 설정」 180~187행 |
| 이름 | `ui_icon_[이름]` (예 `ui_icon_gold.png`) | `UIAssetGuide.md` 「에셋 명명 규칙」 196행 |
| 폴더 | `Assets/_Project/Sprites/UI/Icons/` | `UIAssetGuide.md` 「폴더 구조」 212행 |
| 비주얼 방향 | 3D 이소메트릭 카툰(Clash of Clans / Clash Royale 레퍼런스) · 밝고 친근 · 선명하고 진한 색 · 외곽선이 멀리서도 구분 | `CommonAssetGuide.md` 「비주얼 방향」 23~29행 |

- **스킬 아이콘 전용 이름 규칙은 없다.** `ui_icon_skill_meteor` 같은 이름을 쓸지는 정해지지 않았다(7절 Q-2).
- 위 Import 규격과 실제 아이콘 파일이 다르다는 관측: `Sprites/UI/Icons/`의 `.png.meta` 22개 중 18개는 `filterMode: 1`, 4개(`ui_icon_gold` · `ui_icon_population` · `ui_icon_rallypoint` · `ui_icon_timer`)는 `filterMode: 0`이다. `ui_icon_gold.png.meta`는 Android 덮어쓰기 `overridden: 1` · `maxTextureSize: 1024` · `textureCompression: 1`. (값이 Unity에서 Point/Bilinear 중 무엇인지는 Unity 열거형 기준 해석 — 문서 담당 **추정**: 0 = Point, 1 = Bilinear.) 이 차이는 이번 작업과 무관 — 「범위 밖 발견」 F-3.

### 2-4. 아이콘이 필요한 스킬

- 스킬 자산 `Assets/_Project/Resources/Config/Skills/Skill_*.asset` 33개 모두 `_icon: {fileID: 0}`(빈 칸) — 메인 세션 확인 · 문서 담당 `grep -c` 재확인.
- 저장소 자산 기준 `_isAvailable: 1`은 14개: 공습 · 포격 지원 · EMP · 연막탄 · 전술 지령(Human), 대지의 갑주 · 화염의 축복 · 서리 감옥 · 메테오(Spirit), 숲의 포효 · 숲의 순풍 · 재생의 뿌리 · 신목의 각성 · 수액 늪(Transcendence). (`_displayName` 디코딩, EMP는 표시 이름이 따옴표 없는 형식이라 파일 이름으로 셈.)
- ⚠️ 15번째 「물결의 가호」(`Skill_Spirit_TideBlessing`)는 **저장소에 자산 파일이 없다.** 설정 도구 `Assets/Editor/Setup/SupportSkillLoadoutSetup.cs`(44 · 423행)가 실행될 때 만드는 자산이고, 커밋 `754e3e7`은 그 도구만 바꿨다(`git show --stat`). 저장소의 `SkillLoadoutConfig.asset`도 아직 옛 `Skill_Spirit_ElementalResonance`를 가리킨다(로드아웃 GUID 대조). 사용자 PC의 자산 상태는 **미확인** — 7절 Q-4.

### 2-5. 🔴 아이콘을 넣어도 설정 도구가 지운다

- 위 설정 도구(메뉴 `Hexiege/Setup/Skills/Create Support Skill Assets And Replace Loadout`, 72행)는 실행할 때마다 **모든 스킬 자산의 `_icon`을 빈 값으로 덮어쓴다** — `WriteValues`의 `so.FindProperty(F_Icon).objectReferenceValue = null;`(747행), 주석 「아이콘은 비워 둔다(아이콘 그림은 추후 UI 작업 — 상위 결정 16). 매번 모든 칸을 다시 쓰므로 멱등이다.」(741행). 검사 단계도 아이콘이 비어 있기를 기대한다(`CheckRef(F_Icon, null)`, 824행).
- 같은 방식으로 메테오의 「발동 VFX」(=바닥 예고 칸 `_activationVfxPrefab`)도 포격 · EMP가 아니면 빈 값으로 쓴다(`ResolveActivationVfx` 690~695행 · 765행). 즉 **예고 프리팹을 칸에 넣은 뒤 이 도구를 다시 돌리면 예고 칸이 비워진다.** (몸체 · 착탄 칸 `_fallingBodyVfxPrefab` · `_impactVfxPrefab`은 이 도구의 필드 목록 113~157행에 없다.)
- 그래서 아이콘 · 예고 프리팹을 자산에 연결하는 단계에서는 이 도구를 어떻게 다룰지(다시 돌리지 않기 / 도구 수정) 정해야 한다 — 7절 Q-5.

### 2-6. 샘플 후보 (제안 — 확정은 사용자)

종족이 다르게, 그리고 모양이 서로 다른 유형으로 골랐다.

| 후보 | 종족 | 왜 이 스킬인가 | 그릴 대상(제안) |
|---|---|---|---|
| **메테오** | Spirit | 이번 시험의 메테오 VFX와 짝. 불 · 빛 표현을 시험 | 불꼬리를 단 운석 |
| **포격 지원** 또는 **공습** | Human | 금속 · 화약 — 기존 UI의 금속 질감 그림풍과 가장 가까워 비교하기 쉬움 | 포탄 / 폭격기 실루엣 |
| **수액 늪** 또는 **숲의 포효** | Transcendence | 자연 · 유기물 — 곡선과 질감 표현을 시험 | 호박색 수액 방울 / 포효하는 짐승 머리 |

- 종족별 시각 방향 출처: `VFXSFXGuide.md` 「종족별 스타일 가이드」(Human 화약 · 금속 · 연기, Spirit 마법 파티클 · 빛 · 크리스탈, Transcendence 자연 · 식물 · 흙 · 동물).

---

## 3. 사운드

### 3-1. 파일 규약 (문서 원문)

| 항목 | 규약 | 출처 |
|---|---|---|
| 형식 | 「wav 파일, 모노(Mono), 44100Hz, 16bit」 (BGM만 스테레오) | `VFXSFXGuide.md` 「SFX 프롬프트 추가 원칙」 440~443행 |
| 이름 | `sfx_[에셋명]_[이벤트].wav`, 소문자 · 언더바. UI 예: `sfx_ui_button_click.wav`. 공격음 묶음: `sfx_<묶음>_<등급>_attack.wav`(묶음 `gun` · `blade` · `strike`, 등급 `light` · `medium` · `heavy`) | 같은 문서 「SFX 파일」 100~128행 |
| 폴더 | UI 효과음 `Audio/SFX/UI/`, 유닛 공격음 `Audio/SFX/Units/` | 같은 문서 「폴더 구조」 · 127행 |
| 길이 | UI 효과음 「0.5초 이내」. 공격음 상한: 총기 약 · 중 · 강 0.20 · 0.40 · 0.70, 날붙이 약 · 중 0.45 · 0.45, 타격 약 · 중 · 강 0.20 · 0.45 · 0.70 (「소리가 들리는 길이」 기준, 하한 없음) | 같은 문서 「오디오 길이 가이드」 · 「1. 유닛 공격 사운드」 상한표 |
| 음색 | 공격음 공통 톤 「카툰 + 묵직함」, 묶음 소리는 **종족 색 없이 중립**. 총기 중 = 「화약이 터지는 한 발 + 짧은 꼬리」, 날붙이 중 = 「긴 날의 휘두름 · 베기, 금속 울림이 조금 더」 | 같은 문서 「등급별 음색 방향」 표 |
| UI 음색 | 「매우 짧고 경쾌하게」, 일반 버튼 클릭 = 「경쾌한 클릭음」 | 같은 문서 「5. UI 사운드」 861~874행 |
| 음량 | 강 · 중 · 약 모두 같은 -26dB로 시작 | 같은 문서 「SFX 프롬프트 추가 원칙」 |

- 현재 `Assets/_Project/Audio/SFX/`에는 `Units/` 폴더 하나와 파일 5개뿐이다(`ls`). `UI/` 폴더는 없다.
- 기존 파일 실측(ffprobe): `sfx_littleknight_attack` 모노 0.432초 · `sfx_eaglearcher_attack` 모노 0.451초 · `sfx_bearguard` · `sfx_boulderspirit` · `sfx_emberspirit` 스테레오 1.045초, 모두 44100Hz 16bit — `VFXSFXList.md` 「1. 완성된 SFX」 표와 일치.
- 기존 wav의 Import 값(`sfx_littleknight_attack.wav.meta`): `loadType: 0` · `compressionFormat: 1` · `quality: 1` · `preloadAudioData: 0` · `forceToMono: 0` · `loadInBackground: 0`. 문서에 오디오 Import 규격은 없다(검색 — `VFXSFXGuide.md` · `GameSystemRules_Sound.md`에 해당 항목 없음).

### 3-2. 보정 도구 `Hexiege/Audio/Normalize Selected SFX`

- 파일: `Assets/Editor/Tools/SfxNormalizeTool.cs`(메뉴, 49행) · `Assets/Editor/Tools/SfxNormalizeCore.cs`(처리 · 기준값).
- **받아들이는 조건:** `.wav`만(124행), 샘플레이트 **44100Hz만**(다르면 변환하지 않고 건너뜀 — 288~289행), **PCM 16bit만**(362행), 피크가 -60dBFS보다 작으면 「사실상 무음」으로 건너뜀(`MinInputPeakDbfs`, 89행).
- **처리:** 모노로 합치기 → 앞(여유 5ms) · 뒤(여유 30ms, 끝 10ms 페이드) 무음 자르기 → 가장 시끄러운 50ms 구간 RMS를 **-26dB**로 → 피크 **-1dBFS** 이하 → 44100Hz 16bit 모노로 덮어쓰기(`SfxNormalizeCore.cs` 59~102행 상수).
- 덮어쓰기 전 원본을 `Assets/_Project/Audio/.backups/`에 복사(`SfxNormalizeTool.cs` 55행, `VFXSFXGuide.md` — git 제외 · PC 전용).
- 길이 경고: 공격음 이름은 상한표로, 표에 없는 `_attack` 이름은 1.0초로 검사(`SfxNormalizeCore.cs` 130 · 169행 부근, `VFXSFXGuide.md`). UI 이름에 대한 길이 경고는 코드에서 찾지 못했다(`_attack` 기준만 확인 — UI 0.5초 검사 없음은 문서 담당 읽기 결과).
- **시사점:** 코드로 처음부터 44100Hz 16bit 모노 · -26dB로 만들면 이 도구를 거치지 않아도 같은 규격이 된다. 다만 「보정 도구를 반드시 거친다」는 문서 지시는 Unity AI 생성물을 전제로 쓴 문장이다(같은 문서 「Unity AI는 오디오 사양 · 길이 · 음량 지시를 지키지 않는다」). 코드 생성물에도 도구를 거치게 할지는 7절 Q-7.

### 3-3. 🔴 UI 효과음은 지금 재생되는 자리가 없다

- 재생 칸은 있다: `AudioManager`(`Assets/_Project/Scripts/Presentation/Audio/AudioManager.cs`)가 `UiSoundEntry`(키 · 클립 · 볼륨, 103~115행) 목록 `_uiSoundEntries`(209행)를 갖고, `PlayUiSfx(UiEffectKey key)`(657행)로 재생한다. 사운드 규칙 4(`GameSystemRules_Sound.md`)대로 SoundConfig가 아니라 AudioManager에 있다.
- 키 목록 `UiEffectKey`(`Assets/_Project/Scripts/Presentation/Effects/UiEffectConfig.cs` 24~33행): ButtonClick · ButtonConfirm · ButtonCancel · PanelOpen · PanelClose · GoldGain · TimerComplete.
- **그러나** ① `PlayUiSfx`를 부르는 코드가 **0곳**이다(`Assets` 전체 `*.cs`에서 정의 외 검색 0건, 씬 · 프리팹의 UnityEvent `PlayUiSfx` 검색 0건). ② AudioManager가 있는 유일한 씬 `Assets/_Project/Scenes/Login.unity`에서 `_uiSoundEntries: []`(빈 목록, 12580행)이다.
- 따라서 **`sfx_ui_button_click.wav`를 만들어도 게임 안에서는 소리가 나지 않는다.** 게임 안에서 들으려면 버튼 쪽 호출 코드와 Login 씬 목록 연결이 필요하다 — 코드 · 씬 변경이므로 이번 시험에서 할지는 7절 Q-6. 시험 판정만이라면 wav 파일을 사용자가 직접 들어 보는 방법도 있다.
- 불일치 관측: 문서의 UI 사운드 6개(`VFXSFXGuide.md` 「5. UI 사운드」 · `VFXSFXList.md` 「UI 사운드」)에는 `sfx_ui_error`(오류/불가)가 있지만 `UiEffectKey`에는 Error 키가 없고, 반대로 코드의 GoldGain · TimerComplete는 문서 UI 사운드 표에 없다 — 「범위 밖 발견」 F-2.

### 3-4. 유닛 공격음 — 재생 자리와 샘플 후보

- 재생 자리는 있다: `SoundConfig`(`Assets/_Project/Scripts/Infrastructure/Config/SoundConfig.cs`)의 `_unitSoundEntries` · `GetUnitAttackClip`(200 · 274행). 저장소 `Assets/_Project/Resources/Config/SoundConfig.asset`의 유닛 항목은 **6개**: Pistoleer(0, 클립 빈 칸 · 볼륨 0.85) · LittleKnight(3) · BoulderSpirit(11) · EmberSpirit(14) · BearGuard(20) · EagleArcher(24)(유닛 번호는 `UnitType` enum, 항목 파싱). SpearMan(4) · LionKnight(22) 항목은 없다.
- 계획표(`VFXSFXList.md` 「유닛 공격 사운드」)에서 **미제작**인 묶음 파일 중 후보(제안 — 확정은 사용자):

| 후보 | 쓰는 유닛(계획) | 동작 근거 | 상한 | 게임에서 바로 들을 수 있나 |
|---|---|---|---|---|
| **`sfx_gun_medium_attack.wav`** (총기 중) | Pistoleer | 「총을 겨누고 쏘기 — 공격 1회에 한 발」, 옛날 화약총(사용자 확인) — `UnitAttackProfile.md` 29 · 84행 | 0.40초 | Pistoleer 항목이 이미 있어 **클립만 넣으면** 된다(자산 수정 필요) |
| **`sfx_blade_medium_attack.wav`** (날붙이 중) | SpearMan · LionKnight | SpearMan 「창 찌르기 — 무기가 길다」, LionKnight 「장검 연속 베기 2타」 — 같은 문서 88~89행 | 0.45초 | 두 유닛 항목이 **없다** — 새 항목 추가가 필요 |
| (대안) `sfx_strike_medium_attack.wav` (타격 중) | DustSpirit · TideSpirit(+EmberSpirit 후보) | 같은 문서 · `VFXSFXList.md` 표 | 0.45초 | DustSpirit · TideSpirit 항목 없음 |

- 메인 세션이 예로 든 「총기 중 · 날붙이 중」이 위 표 앞 두 줄이다.
- 묶음 소리는 여러 유닛이 같은 파일을 쓰므로 「같은 클립 동시 3개 · 0.05초」 한도를 함께 쓴다(`GameSystemRules_Sound.md` 규칙 13).

---

## 4. 메테오 VFX

### 4-1. 규격 요약 (원문 인용)

**프리팹 3개 분리** — `Docs/Assets/SkillVFXDesign.md` 「V2 메테오」 표(166~173행):

| # | 프리팹 | 칸(`Skill_Spirit_Meteor`) | 크기 · 시간 (원문 요지) |
|---|---|---|---|
| ① | `vfx_meteor_warning` | 「발동 VFX」(기준 반경 2) | 「**2-2 크기 규격** — 고정 링 바깥 가장자리 = 2. … 「예고 기준 시간」(지금 1.5초) 동안 줄어 착탄 순간 끝나게 만들고 그 값을 자산 칸에 적는다」. 모양 = 「고정 범위 링 + 수축 카운트다운 링 + 채움 빛(결정 23 — 잠정)」. 만드는 방법 = 「첫 `vfx_meteor_fall`에서 운석 레이어 3개(Meteor_Core · Meteor_Fire · Meteor_Smoke)를 지우고 이름을 바꾼다(사용자 작업 예정)」 |
| ② | `vfx_meteor_body` | 「떨어지는 몸체 VFX」 | 「인페르노 투사체(`vfx_infernospirit_tracer`) 구조를 ×5로 키우고 바위 구체(Rock_Core, 구 메시)를 더한다. 꼬리 = World 입자 + Rate over Distance. 불꽃 레이어는 카메라 쪽으로 (0, 0.74, −0.52) 당긴다. … 루트 배율 1 고정 … 반복(Looping ON · Stop Action None) … 앞(+Z)이 낙하 방향. 입자 수명 = 꼬리 길이」 |
| ③ | `vfx_meteor_impact` | 「착탄 VFX」(기준 반경 2) | 「착탄 폭발 **1.8초**, 피해 · 화상 시작과 같은 순간」, 「1회. 결정 25 적용 — 폭발 · 파편이 판정 반경을 10% 이내로(≤ R0 × 1.1 = 2.2) 넘는 것 허용」 |

**2-2 크기 규격**(`SkillVFXDesign.md` 50~62행, 원본 `VFXSFXGuide.md` 「코드 계약」 17): 「고정 링의 가장 진한 선의 바깥 가장자리 = R0(선 가운데가 아니다)」 · 「흐린 꼬리(번짐 · 글로우) ≤ R0 × 1.05」 · 「입자 크기 = 2 × R0 ÷ q」 · 「안쪽 채움 빛 ≥ R0 × 0.9」 · 「줄어드는(수축) 링의 시작 크기 = 고정 링」 · 「Hierarchy · 회전 없음, 렌더러 Max Particle Size 상한이 큰 링을 잘라 작게 그리지 않는지 확인」. 적용 범위(2026-11-23 결정): 「착탄 폭발 · 파편처럼 순간적인 연출은 결정 25 … 예고 링 · 구역 경계처럼 범위 경계를 보여 주는 표시는 이 규격」.

**공통 규격**(`SkillVFXDesign.md` 2-1): 폴더 `Assets/_Project/Prefabs/VFX/Skills/` · 피벗 = 지면 목표점 · Scaling Mode Hierarchy · 루트 회전 항등 · 팀 색 없음 · 게임이 루트에 +0.06을 더함(바닥 레이어 로컬 Y ≥ 0) · **프리팹에 AudioSource를 넣지 않는다**(「코드 계약」 9) · R0 = 2.0.

**「코드 계약」 16**(`VFXSFXGuide.md` 393~404행 — 지금 코드가 하는 일) 중 제작에 걸리는 문장:
- 바닥 예고: 「발동 알림을 받은 순간 1번. … 크기 = 루트 한 배율 「판정 반경 ÷ 기준 반경」 … 재생 속도 = 예고 기준 시간 ÷ 착탄 지연(0.1~10배로 제한 …)」.
- 떨어지는 몸체: 「프리팹은 위 1번 상태 이펙트 계약(모든 파티클 Looping ON · Stop Action None, 1개 이상)을 지킨다 — 재생 전에 검사하고 어기면 재생하지 않는다(`MeteorVfxSkipped Slot=Body Reason=LoopContract`)」 · 「크기 = 프리팹 원본(루트 배율 1 고정)」 · 「착탄 시각에 꼬리 정지」.
- 착탄 폭발: 「「받은 시각 + 착탄 지연」에 1번. 위치 = 조준점 바닥, 회전 없음, 크기 = 「판정 반경 ÷ 기준 반경」」.
- 「예고 · 착탄 폭발은 1회 재생 — 모든 파티클 Looping OFF. 칸이 채워지면 회귀 스위트 M-T1이 예고 · 착탄은 반복 없음, 몸체는 반복 계약을 검사한다(빈 칸은 통과). … 모든 레이어를 Scaling Mode Hierarchy로 둔다(… 코드 검사 없음)」.
- 회귀 검사 위치: `Assets/Editor/Tools/Combat/RunUnitActionSelfValidation.Meteor.cs` 16~17행(M-T1 「채워진 VFX 칸만 계약 검사(예고 · 착탄 = 반복 없음, 몸체 = 반복 계약) · 예고 기준 시간 1.5」).
- 1회성 프리팹 일반 계약(「코드 계약」 1): 「Looping OFF · Stop Action None · … 풀에서 재사용됨을 전제(스스로 파괴하지 않는다)」. 착탄은 1.8초라 그 표의 「길이 약 1초 이하」(유닛 착탄 기준)보다 길다 — 스킬 착탄은 V2 표의 1.8초가 정한 값이다.

### 4-2. 🔴 `vfx_meteor_body.prefab` 점검 결과 — 문서는 「미제작 · 빈 칸」, 실제는 「있음 · 연결됨」

**파일 이력**(`git log`): `dd9f577`(2026-11-23 19:21 +0900, 메시지 「.」 — 프리팹 33,923행 추가) → `43dbf22`(같은 날 22:07 +0900, 메시지 「.」 — 같은 파일 +10,116 · −433). 두 커밋 모두 현재 HEAD의 조상이다(`git merge-base --is-ancestor`).

**자산 연결:** `Skill_Spirit_Meteor.asset`의 `_fallingBodyVfxPrefab`이 이 프리팹 GUID `7e8dfaf7ffa63874c8e9e68e62f58425`를 가리킨다. 커밋 `36f5d60` 「Meteor: connect vfx_meteor_body to falling body VFX slot」(2026-11-23 10:26 UTC). 예고 칸 `_activationVfxPrefab` · 착탄 칸 `_impactVfxPrefab`은 `{fileID: 0}`(빈 칸). 자산 값: `_impactDelay: 1.5` · `_vfxReferenceRadius: 2` · `_warningVfxReferenceTime: 1.5` · `_fallingBodyStartOffset: {x: -3, y: 6, z: 2}` · `_fallingBodyEulerOffset: 0`.

**프리팹 구성**(문서 담당 YAML 파싱 — scratchpad 스크립트, 렌더 확인 아님):

| 오브젝트 | 위치 | Looping | Stop Action | Sim Space* | Scaling* | 방출 | 수명 | 크기 | 재료 |
|---|---|---|---|---|---|---|---|---|---|
| `vfx_meteor_body`(루트) | 0 · 배율 1 · 회전 항등 | 1 | 0 | Local | Hierarchy | 꺼짐 | — | — | 렌더러 꺼짐 · 재료 없음 |
| `Fireball_Rim` | 0 | 1 | 0 | Local | Hierarchy | 초당 12 | 0.3 | 2.1~2.3 | `Mat_VFX_Smoke` |
| `Smoke_Tail` | 0 | 1 | 0 | World | Hierarchy | 거리당 1.6 | 1.1~1.3 | 0.9~1.2 | `Mat_VFX_PuffCloud` |
| `Flame_Tail` | 0 | 1 | 0 | World | Hierarchy | 거리당 4 | 0.8~1.0 | 1.1~1.4 | `Mat_VFX_Flame` |
| `Flame_Wake` | 0 | 1 | 0 | Local | Hierarchy | 초당 20 | 0.25~0.35 | 0.9~1.3 | `Mat_VFX_Flame` |
| `Fireball_Body` | 0 | 1 | 0 | Local | Hierarchy | 초당 26 | 0.3~0.4 | 1.3~1.7 | `Mat_VFX_Flame` |
| `Fireball_Hot` | 0 | 1 | 0 | Local | Hierarchy | 초당 18 | 0.25~0.35 | 0.9~1.2 | `Mat_VFX_Flame` |
| `Embers` | 0 | 1 | 0 | World | Hierarchy | 거리당 3 | 0.6~1.0 | 0.16~0.28 | `Mat_VFX_Smoke` |
| `Core_Hot` | 0 | 1 | 0 | Local | Hierarchy | 초당 8 | 0.3 | 0.65~0.8 | `Mat_VFX_GlowAdditive` |

\* `moveWithTransform` 0/1 · `scalingMode` 0을 Local/World · Hierarchy로 읽은 것은 대조 근거가 있다: 「전부 Hierarchy」로 기록된 포격 프리팹(`VFXSFXGuide.md` 「코드 계약」 10)이 `scalingMode: 0` 10개뿐이고, 「몸체 Local / 꼬리 World」로 기록된 `vfx_infernospirit_tracer`(「코드 계약」 8)의 몸체 `Core`가 0, 꼬리 `Flame_Trail` 등이 1이다.

- 렌더러 9개 모두 렌더 모드 0, `m_Mesh: {fileID: 0}`(메시 없음), `m_MaxParticleSize: 1`, 피벗 0. AudioSource · 스크립트(MonoBehaviour) 없음. Burst 0개. Trails 모듈 · 서브 이미터 모두 꺼짐.

**규격 대조:**

| 규격(V2 ② · 코드 계약 16) | 실제 | 판정 |
|---|---|---|
| 모든 파티클 Looping ON · Stop Action None (코드가 재생 전 검사) | 9개 모두 Looping 1 · Stop Action 0 | **맞음** — 코드 검사 통과 조건 충족(실행 미확인) |
| 루트 배율 1 | 1 · 1 · 1 | 맞음 |
| 모든 레이어 Hierarchy | 9개 모두 | 맞음 |
| 꼬리 = World 입자 + Rate over Distance | `Smoke_Tail` · `Flame_Tail` · `Embers` World + 거리당 방출 | 맞음 |
| 프리팹에 AudioSource 없음 · 커스텀 스크립트 없음 | 없음 | 맞음 (원본 인페르노 투사체에는 `TracerProjectile` 스크립트가 있는데 몸체에는 없다 — 계약대로) |
| **바위 구체(Rock_Core, 구 메시)를 더한다** | `Rock_Core` 오브젝트 **없음**(`m_Name: Rock_Core` 0건), 메시 렌더러 0개 | **다름** — 몸체가 불꽃 · 연기 파티클로만 이루어져 있다 |
| 불꽃 레이어를 카메라 쪽으로 (0, 0.74, −0.52) 당긴다 | 모든 자식 Transform 위치 0, Shape 위치 0, 렌더러 피벗 0 | **다름** — 당김 값이 어디에도 없다 |
| 인페르노 투사체 구조 ×5 | 인페르노 `Core` 크기 0.14 → 몸체 `Core_Hot` 0.65~0.8(약 ×4.6~5.7), 인페르노 `Flame_Body` 0.12~0.2 → `Fireball_Body` 1.3~1.7(약 ×8.5~10.8). 레이어 이름 · 개수도 다르다(인페르노 5개: Core · Flame_Body · Flame_Trail · Ember_Trail · Smoke_Wisp) | **그대로 ×5는 아님** — 새로 구성한 것으로 보인다(추정) |
| 앞(+Z)이 낙하 방향 | 파티클 방향성(Shape 방향 등)으로 판정할 수 있는 근거를 찾지 못했다 | **미확인** — 화면 확인 필요 |
| 보기 좋음 | — | **미확인** (2026-11-23 재확인 로그는 세 칸 모두 `NoPrefab` — 메테오 Task Plan 14-10 — 즉 연결 커밋 이전 회차이며, 연결 뒤의 실기 관측 기록은 찾지 못했다) |

- 원 기획의 열린 항목 「착탄 때 바위 구체(Rock_Core)만 즉시 지우기」(SkillVFXDesign V2 열린 항목, 메테오 Task O-11)는 **지울 바위 구체가 없어** 지금 프리팹으로는 해당이 없다.
- 이 프리팹을 누가 · 무엇으로 만들었는지(사용자가 Unity AI로? 다른 세션이?)는 커밋 메시지가 「.」라 **미확인**이다. `36f5d60`은 Claude 세션 서명(Co-Authored-By)이 있다.

**문서와의 불일치(사실 기록 — 이번 작업에서 고치지 않는다):**

| 문서 · 위치 | 지금 적힌 내용 | 실제 |
|---|---|---|
| `Docs/Assets/SkillVFXDesign.md` V2 제목 · ② 행 · 「자산 값」 | 「칸 준비됨 · 미제작」 · 「프롬프트 전달 완료 · 사용자 미제작」 · 「세 칸은 비어 있다」 | 프리팹 있음 · 몸체 칸 연결됨 |
| `Docs/Assets/VFXSFXGuide.md` 「코드 계약」 16 첫 단락 | 「미제작, 세 칸 모두 비어 있다」 | 위와 같음 |
| `Docs/Assets/VFXSFXList.md` 「스킬 발동 이펙트」 메테오 행 | 「칸 준비됨 · 미제작」 | 위와 같음 |
| `.claude/agent-memory/asset-prompt-crafter/MEMORY.md` 273~276행 | 「`vfx_meteor_body` prompt delivered, not made yet.」 · 「scaled ×5 plus a rock sphere (Rock_Core, mesh)」 | 위와 같음 · Rock_Core 없음 |

### 4-3. 예고 · 착탄을 만들 때 쓸 수 있는 기존 재료 · 셰이더 · 텍스처

**셰이더:** VFX 재료는 모두 URP 내장 파티클 셰이더다. GUID `0406db5a14f94604a8c57ccfbc9f3b46` = `Particles/ParticlesUnlit.shader`, `b7839dad95683814aa64166edc107ae2` = `Particles/ParticlesLit.shader`(Unity 설치 폴더 `…/BuiltInPackages/com.unity.render-pipelines.universal/Shaders/Particles/*.meta` 대조). 프로젝트 자체 셰이더(`Assets/_Project/Shaders/SkillAimOverlay.shader`, `Shaders/UI/RotatingBorderUI*.shader`, `Materials/Tiles/SG_HexTile.shadergraph`)는 VFX용이 아니다(이름 · 위치 기준 — 내용 미확인).

**재료(`Assets/_Project/Materials/VFX/`)** — 텍스처 평균색은 문서 담당이 Pillow로 잰 값(알파 > 16 픽셀):

| 재료 | 셰이더 | 텍스처 | 텍스처 색 | 쓰임 후보 |
|---|---|---|---|---|
| `Mat_VFX_Ring.mat` | Unlit · `_Blend 2` | `Art/VFX/Pistoleer/vfx_shock_ring.png` 128² | 흰색 | 예고 고정 링 · 수축 링 (첫 `vfx_meteor_fall`의 `Warn_Outer_Ring` · `Warn_Countdown_Ring`이 사용) |
| `Mat_VFX_GlowAdditive.mat` | Unlit · `_Blend 2` | `Art/VFX/Pistoleer/vfx_soft_glow.png` 128² | 흰색 | 예고 채움 빛(`Warn_Fill`이 사용) · 착탄 섬광 · 따뜻한 불티(「코드 계약」 6 권장) |
| `Mat_VFX_Smoke.mat` | Unlit · `_Blend 0` | `vfx_soft_glow.png`(같은 텍스처) | 흰색 | 착탄 연기 · 먼지(「코드 계약」 5 승인 예) |
| `Mat_VFX_PuffCloud.mat` | Unlit · `_Blend 0` | `Art/VFX/Death/vfx_puff_cloud.png` 128² | 흰색 | 착탄 연기 덩어리 |
| `Mat_VFX_Flame.mat` | Unlit · `_Blend 1` | `Prefabs/VFX/_Shared/tex_vfx_flame_flipbook.png` 1024² | 회색(평균 99) | 착탄 불덩이 |
| `Mat_VFX_HexFissures.mat` | Unlit | `Art/VFX/QuakeSpirit/vfx_hex_fissures.png` | (미측정) | 착탄 바닥 균열 후보 |
| `Mat_VFX_Cannonball.mat` | **Lit** · 불투명(`_Surface 0`) | `Art/VFX/Human/vfx_cannonball.png` 1024² | 어두운 회색(48 · 48 · 52) | 메시 전용 — 평면 그림에 쓰면 네모로 보인다(SkillVFXDesign V2 「프롬프트 쪽 잘못」) |
| 그 밖 | Unlit | LightningBolt · SharpSpark(청록 — 따뜻한 색에 쓰면 초록빛, 「코드 계약」 6) · Petal · PoisonSplat · QuakeDustGrain · ToxicBubble · WaterOrb | — | 메테오와 맞지 않음 |

- `_Blend` 숫자가 Alpha/Premultiply/Additive 중 무엇인지는 URP 셰이더 속성 값 해석 — **추정**(2 = Additive 계열로 보이나 미확인).
- **링 텍스처 측정(q 값의 근거):** `vfx_shock_ring.png` 알파를 반폭 대비 거리로 5% 구간 평균하면 0.65~0.70 구간 0.90 · **0.70~0.75 구간 0.99(정점)** · 0.75~0.80 구간 0.85 · 0.80~0.85 구간 0.57 · 0.95~1.00 구간 0.04. 문서의 「텍스처 정점 0.72」(`VFXSFXGuide.md` 「코드 계약」 17 조사 수치)와 맞다. 「가장 진한 선의 바깥 가장자리」를 어느 알파에서 끊을지(q)는 정해지지 않았다 — 7절 Q-9.
- **공용 재료는 고치지 말고 Start Color로 색을 입힌다**(「코드 계약」 5).
- 재사용 · 참고 가능한 기존 프리팹: `Assets/_Project/Prefabs/VFX/Skills/vfx_meteor_fall.prefab`(예고 링 3층 `Warn_Outer_Ring` · `Warn_Countdown_Ring` · `Warn_Fill` + 운석 3층, 렌더 모드 2 · Looping 0 · 길이 1.5~1.6초 — 파싱), `Prefabs/VFX/Units/vfx_infernospirit_impact.prefab` · `Prefabs/VFX/Units/vfx_cannon_impact.prefab` · `Prefabs/VFX/Buildings/vfx_flightfacility_bombardment.prefab`(착탄 참고). SkillVFXDesign은 예고를 「`vfx_meteor_fall`에서 운석 레이어 3개를 지우고 이름을 바꾼다」로 적어 두었다 — 기존 파일을 고치는 방식이므로, 「기존 파일 덮어쓰기 금지」와 맞추려면 **사본을 새 이름으로** 만드는 방식인지 확인이 필요하다(7절 Q-8).
- 새 텍스처가 필요할 수 있는 것: 착탄의 충격파 · 그을음 자국 등. 기존 텍스처로 될지, Pillow로 새 PNG를 만들지는 Plan에서 정한다.

### 4-4. 프리팹을 코드로 만드는 방법 (선택지 — 결정은 Plan)

| 방법 | 내용 | 장점 | 주의 |
|---|---|---|---|
| A. Unity batchmode + 에디터 스크립트 | Unity API(`ParticleSystem` 모듈 설정 → `PrefabUtility.SaveAsPrefabAsset`)로 프리팹을 만든다 | Unity가 직렬화 · GUID · `.meta`를 정확히 만든다 | 에디터 스크립트 파일이 필요(저장소에 두면 WORKFLOW [5-2] 「에디터 스크립트 최소 유지 기준」 검토 대상). scratchpad 사본 프로젝트에서 돌리면 저장소를 건드리지 않는다 |
| B. YAML 직접 작성 | 기존 프리팹 YAML을 본떠 텍스트로 쓴다 | Unity 없이 가능 | ParticleSystem 직렬화가 매우 길다(몸체 43,606행). 오류 위험이 크고 GUID · fileID를 손으로 관리해야 한다 |

- 어느 쪽이든 **화면 확인은 사용자 Unity에서** 한다(1-2).

---

## 5. 영향 범위와 위험

| # | 위험 | 근거 | 대응 방향(선택지 — Plan에서 결정) |
|---|---|---|---|
| R-1 | **씬 자동 저장 사고 재발** — 검증 자동화 중 관계없는 설정 메뉴가 Game 씬을 열고 자동 저장한 사고 | `.claude/mistakes.md` 「2026-10-07 Unrelated MistShrine scene setup ran and autosaved Game during validation automation」 — 교훈 「Confirm current exact menu identity before dispatch and verify the actual terminal operation immediately afterward. Treat scene-switch/disk-save effects independently from validation success」 | batchmode는 **scratchpad 사본 프로젝트에서만** 실행 · 씬을 여는 메뉴는 부르지 않음 · 실행 뒤 저장소 `git status`로 변경 0 확인 |
| R-2 | **기존 파일 덮어쓰기** — `vfx_meteor_fall` · `vfx_meteor_body` · 기존 wav · 기존 아이콘 | 사용자 범위 결정 3(「기존 vfx_meteor_body.prefab 은 점검 · 보고만」), CLAUDE.md 규칙 1 · 6 | 새 이름으로만 만든다. 이름이 겹치면 멈춘다 |
| R-3 | **설정 도구 재실행이 아이콘 · 예고 칸을 지움** | 2-5 | 연결 단계 전에 도구를 다룰 방법을 정한다(Q-5) |
| R-4 | **검증 안 된 품질 주장이 문서로 퍼짐** | `.claude/mistakes.md` 「2026-08-24 검증 안 된 사실 주장을 여러 문서로 전파」 — 「적혀 있는 사실 주장을 검증 없이 인용하지 않는다 … 없으면 "미확정"으로 표시」 | 「코드로 만든 에셋이 쓸 만하다」는 **사용자 판정 전까지 어떤 상설 문서에도 적지 않는다.** 수치 검사 통과 ≠ 보기 · 듣기 좋음 |
| R-5 | `.meta` · GUID | Unity가 없는 곳에서 파일만 넣으면 사용자 Unity가 새 GUID를 만든다. 나중에 이름을 바꾸면 연결이 끊긴다(`VFXSFXGuide.md` 「SFX 파일」 마지막 줄 — 「Unity 안에서 바꿔야 `.meta` GUID가 유지돼」) | 채택된 이름으로 한 번에 넣는다 |
| R-6 | 문서 불일치(4-2)를 모르고 작업 | 4-2 | 몸체 상태는 「있음 · 연결됨 · 규격 일부 다름」으로 전제한다. 문서 정정은 별도 결정(Q-1) |
| R-7 | 저장소 자산과 설정 도구의 시점 차이 | 2-4 — 저장소 `Skill_Spirit_Meteor.asset`에는 도구가 매번 쓰는 `_extraEffects` 칸 줄 자체가 없다(2026-11-16 A-4 추가 칸, 도구 767~768행 · `SkillDefinition.cs` 233행 — 전술 지령 · 대지의 갑주 · 재생의 뿌리 자산에는 있다). 즉 저장소의 메테오 자산은 그 뒤 도구로 다시 쓰인 적이 없는 상태로 보인다(추정). 물결의 가호 자산도 없다 | 사용자 PC 자산이 저장소와 다를 수 있다 — 자산을 수정하는 단계라면 먼저 사용자에게 확인 |

**생성물을 처음 어디에 둘지 — 선택지(결정은 Plan):**

1. **scratchpad에만 샘플을 만들고** 파일로 사용자에게 보여 준다(그림 미리보기 · wav 파일) → 사용자가 채택한 것만 `Assets/`에 넣는다.
2. `Assets/` 안의 **시험용 폴더**(예: 이름에 「trial」을 넣은 폴더)에 바로 넣어 사용자가 Unity에서 본다 → 채택분만 정식 폴더로 옮긴다(Unity 안에서 옮겨야 GUID 유지).
3. 정식 폴더 · 정식 이름으로 바로 넣는다(칸 연결은 하지 않음).

- 이펙트(프리팹)는 Unity에서 봐야 판정되므로 1번만으로는 판정할 수 없다 — 2 또는 3이 필요할 수 있다(추정).
- scratchpad는 재부팅 · 정리로 지워질 수 있다(이 환경 안내) — 채택분은 오래 남는 곳에 옮겨야 한다.

---

## 6. 범위 밖 발견 (제안만 — 이번 작업에서 하지 않는다)

| # | 발견 | 근거 | 제안 |
|---|---|---|---|
| F-1 | 메테오 몸체 상태가 상설 문서 3곳 · 에이전트 메모리 1곳과 다르다 | 4-2 표 | 사용자 확인 뒤 문서 담당이 「있음 · 몸체 칸 연결됨 · Rock_Core 없음 · 불꽃 당김 없음」으로 정정 |
| F-2 | UI 사운드 키 목록이 코드와 문서에서 다르다(문서 `sfx_ui_error` ↔ 코드 Error 키 없음, 코드 GoldGain · TimerComplete ↔ 문서 UI 사운드 표 없음) | 3-3 | UI 사운드를 실제로 붙일 때 목록을 하나로 맞춘다 |
| F-3 | 아이콘 4개의 Filter Mode 값이 UI 가이드(Bilinear)와 다르다 | 2-3 | 화면에서 문제가 있는지 사용자 판단 |
| F-4 | 설정 도구가 실행마다 `_icon`과 메테오 예고 칸을 비운다 | 2-5 | 아이콘 도입 시 도구에서 그 두 칸을 「건드리지 않음」으로 바꾸는 코드 작업(game-programmer) |
| F-5 | 스킬 패널의 「테스트용 임시 라벨」이 아이콘 도입 시 제거 대상으로 표시돼 있다 | 2-1 | 아이콘이 채택되면 라벨 처리 결정 |

---

## 7. 미결 · 사용자 확인 필요

| # | 질문 | 왜 필요한가 |
|---|---|---|
| Q-1 | `vfx_meteor_body`를 지금 상태(Rock_Core 없음 · 불꽃 당김 없음)로 둘 것인가, 규격대로 고친 **새 판**을 만들 것인가? 문서 정정(F-1)을 언제 할 것인가? | 사용자 범위는 「점검 · 보고만」. 다음 행동은 사용자 결정 |
| Q-2 | 스킬 아이콘 파일 이름 · 폴더 (`Sprites/UI/Icons/ui_icon_skill_<스킬>` 등) | 문서에 스킬 아이콘 이름 규칙 없음(2-3) |
| Q-3 | 아이콘 샘플 2~3개를 어느 스킬로 할지(2-6 후보), 그리고 이번 시험에서 스킬 자산에 연결 · 게임 화면 확인까지 할지, 그림 파일 확인만 할지 | 연결하면 자산 수정 · 설정 도구 문제(Q-5)가 함께 걸린다 |
| Q-4 | 사용자 PC의 스킬 자산이 저장소와 같은가(물결의 가호 자산 · 로드아웃) | 2-4 · R-7 |
| Q-5 | 아이콘 · 예고 프리팹을 칸에 넣을 경우 설정 도구를 어떻게 할지(다시 돌리지 않기 / 도구 수정) | 2-5 |
| Q-6 | UI 클릭음을 이번에 게임 안에서 재생되게 할지(호출 코드 + Login 씬 목록 연결 — 코드 · 씬 변경), 아니면 파일 청취만 할지 | 3-3 — 지금은 재생 자리가 없다 |
| Q-7 | 코드로 만든 소리도 `Normalize Selected SFX` 도구를 거치게 할지 | 3-2 |
| Q-8 | 예고 프리팹을 「`vfx_meteor_fall` 사본에서 운석 레이어를 지운 새 파일」로 할지, 처음부터 새로 만들지 | 4-3 — SkillVFXDesign의 방법은 기존 파일 수정형 |
| Q-9 | 예고 링의 「가장 진한 선 바깥 가장자리」를 텍스처 알파 몇에서 끊을지(q 값) | 4-3 측정 — 문서에 기준 알파 없음 |
| Q-10 | 공격음 샘플 1~2개를 무엇으로 할지(3-4 후보), 그리고 SoundConfig 칸 연결까지 할지 | Pistoleer는 클립만, 날붙이 중은 새 항목 필요 |
| Q-11 | 생성물을 처음 어디에 둘지(5절 선택지 1~3) | 사용자 지시 — Plan에서 결정 |
| Q-12 | 메테오 착탄 폭발의 모양 · 레이어 구성(섬광 · 불덩이 · 연기 · 파편 · 바닥 자국 등) | SkillVFXDesign ③은 크기 · 시간만 정했고 모양은 정해지지 않았다 |
