# Game System Rules — 사운드 시스템

- **목적·답하는 질문:** BGM 전환·효과음·볼륨 제어가 따라야 할 동작을 판단한다.
- **포함:** AudioManager 책임, 최초 진입·씬/게임 상태별 BGM, SFX 호출·한도·2D 정책, 볼륨 저장·UI, 향후 보류
- **제외·담당 문서:** 구체 VFX/SFX 연결·제작은 [VFXSFXList](../Assets/VFXSFXList.md)·[VFXSFXGuide](../Assets/VFXSFXGuide.md), 현재 완료/미완은 [PROJECT_STATUS](../PROJECT_STATUS.md)·[ROADMAP](../ROADMAP.md)
- **권위원본·주요 참조:** 사운드 동작·책임 규칙 원본; 미확정 Victory/Defeat 분리를 현재 규범으로 승격하지 않음
- **갱신 조건·방법:** 사운드 동작·Inspector 한도·저장 계약 승인 변경 때 본문을 갱신하며 날짜별 실행 경위는 상세 이력에 둔다.

---

## 목차

- [아키텍처 규칙](#아키텍처-규칙)
- [BGM 규칙](#bgm-규칙)
- [SFX 규칙](#sfx-규칙)
- [볼륨 규칙](#볼륨-규칙)

---

## 아키텍처 규칙

**규칙 1. 역할 분리 원칙**
EffectManager는 VFX(파티클)만 담당하며 오디오 코드가 한 줄도 포함되어서는 안 된다.
BGM과 SFX 전체는 AudioManager가 전담한다.
VFX 프리팹에는 AudioSource를 두지 않는다. VFX와 함께 나는 소리는 규칙 15에 따라 AudioManager로만 재생한다. *(2026-11-02 추가 — 사용자 승인. VFX 프리팹 4개에 붙어 있던 AudioSource는 2026-11-03 모두 꺼졌고(1회성 메뉴, 미커밋) 컴포넌트 삭제는 큰 전투 테스트 통과 뒤다 — [효과음 task Plan](../_Tasks/2026-11-02/13_39_unit-attack-sfx-tiering/Plan.md) RM-1 · 17절. 2026-11-03 갱신, 종전 「… RM-1에서 진행 중」)*

**규칙 2. AudioManager 레이어 및 생명주기**
AudioManager는 Presentation 레이어에 배치하며 `SingletonMonoBehaviour<AudioManager>`를 상속한다.
DontDestroyOnLoad를 통해 Login → Lobby → Game 씬 전반에 걸쳐 유지된다.
Login.unity 씬의 `[Audio]` 오브젝트에 컴포넌트로 부착한다.

**규칙 3. SoundConfig 레이어 의존 범위**
SoundConfig는 Infrastructure/Config 레이어에 배치하며, Domain 레이어 타입(UnitType, BuildingType, RaceId)만 키로 사용할 수 있다. *(2026-11-03 개정 — 사용자 승인([타워 공격 표현·소리 개편 Plan](../_Tasks/2026-11-02/15_48_tower-attack-presentation-restructure/Plan.md) 9절 S-1). 괄호가 전체 목록인지 예시인지 문구로 정해지지 않아 타워 공격음 칸의 종족 키(`RaceId` — `Domain/Common/RaceId.cs`)를 명시했다. 종전: 「… Domain 레이어 타입(UnitType, BuildingType)만 키로 사용할 수 있다.」)*
Presentation 레이어 타입(UiEffectKey 등)을 SoundConfig에서 참조하는 것은 레이어 위반이다.

**규칙 4. UI SFX 관리 위치**
UI SFX(`UiEffectKey` 키)는 SoundConfig에 포함하지 않는다.
UI SFX 매핑은 AudioManager가 직접 `[SerializeField] List<UiSoundEntry>` 형태로 보유한다.
UiEffectKey는 Presentation 레이어 타입이므로 AudioManager(Presentation)에서만 참조 가능하다.

**규칙 5. null-safe 호출 원칙**
모든 `AudioManager.Instance` 접근은 반드시 `?.` 연산자를 사용한다.
개발 중 Login 씬을 거치지 않고 Game 씬에 직접 진입하는 경우 Instance가 null일 수 있으므로,
null인 경우 사운드 없이 동작하는 것이 정상 상태이다.

---

## BGM 규칙

**규칙 6. BGM 전환 시점 정의**
BGM은 아래 시점에 전환된다.

| 트리거 | BGM | 전환 방식 |
|--------|-----|----------|
| AudioManager Initialize() — 현재 씬 이름 확인 | 씬별 BGM | 즉시 재생 |
| SceneManager.activeSceneChanged → "Login" | Login BGM | 크로스페이드 |
| SceneManager.activeSceneChanged → "Lobby" | Lobby BGM | 크로스페이드 |
| GameEvents.OnGameStarted | Battle BGM | 크로스페이드 |
| GameEvents.OnSuddenDeathStarted (서든데스 진입, 2026-12-17) | SuddenDeath BGM | 크로스페이드 |
| GameEvents.OnGameEnd (싱글/멀티 공통) | 승리/패배 BGM, 무승부(승자 Neutral)는 게임종료 BGM | 크로스페이드 |

> 현재 Splash는 Login 씬 내부의 `SplashOverlay`로 처리하며 Login BGM을 사용한다.
> 향후 별도 Splash 씬을 도입할 경우 씬 전환 트리거와 전용 BGM 여부는 별도로 설계한다.

**규칙 7. BGM 초기 재생 방식**
`SceneManager.activeSceneChanged`는 씬이 변경될 때만 발생하므로, AudioManager가 처음 초기화되는 씬의 BGM은 이벤트로 트리거할 수 없다.
`Initialize()` 내에서 `SceneManager.GetActiveScene().name`으로 현재 씬 이름을 확인하여 즉시 재생해야 한다.

**규칙 8. BGM 크로스페이드**
BGM 전환은 항상 크로스페이드로 처리한다. 즉시 전환(Stop → Play)은 금지한다.
기본 크로스페이드 시간: 1.0초 (SoundConfig의 `bgmCrossfadeDuration`으로 조정 가능).
크로스페이드 도중 새 전환이 요청되면 기존 코루틴을 StopCoroutine한 뒤 새 크로스페이드를 즉시 시작한다.
이때 StopCoroutine만으로는 페이드아웃 중이던 채널이 계속 재생되어 이전 BGM이 새 BGM과 겹친다. 따라서 코루틴 중단 직후, 페이드아웃 중이던 채널(active가 아닌 채널)을 즉시 `Stop()`(+ volume 0, clip null)하여 강제 정리해야 한다. (2026-07-08 BUG-1 수정)
AudioSource A/B 두 채널을 번갈아 사용하여 크로스페이드를 구현한다.

**규칙 9. Game 씬 로딩 중 BGM**
Game 씬 전환 직후부터 `GameEvents.OnGameStarted`가 발행되기 전까지는 Lobby BGM이 그대로 유지된다.
`OnGameStarted` 발행 시점에 Battle BGM으로 크로스페이드한다.

**규칙 10. BGM 클립 미할당 처리**
SoundConfig에서 특정 씬/상황에 해당하는 BGM 클립이 비어있으면(null) 무음으로 전환한다.
이전 BGM을 유지하지 않는다.

**규칙 11. Victory/Defeat BGM 분리 (향후 작업)**
V1에서는 싱글/멀티플레이 구분 없이 `GameEvents.OnGameEnd` 발생 시 동일한 게임종료 BGM을 재생한다.

향후 조건이 충족되면 아래와 같이 분리한다:
- 선행 조건: `LocalPlayerTeam.Set()`이 싱글/멀티플레이 모두에서 올바르게 호출됨을 보장
- 싱글/멀티 모두 승리팀이 로컬 플레이어 팀과 같으면 Victory BGM, 다르면 Defeat BGM을 재생한다. 팀 판별 수단의 정확한 설정이 선행 조건이며 현재 V1 동작을 바꾸지 않는다. 이전 고정 색상 예시는 [이전 원문](../History/ImplementationVerificationHistory.md#role-maintenance-20261016-round2-rules-sound-01)다.
- 이 작업은 팀 판별 수단 확보 후 별도 태스크로 진행한다.

---

## SFX 규칙

**규칙 12. SFX 2D 고정 정책**
모든 SFX AudioSource의 `spatialBlend`는 0(완전 2D)으로 설정한다.
헥스 그리드를 위에서 내려다보는 시점 특성상 거리감 기반 3D 오디오는 적용하지 않는다.

**규칙 13. SFX 동시 재생 한도**
동시에 재생 가능한 최대 SFX 개수는 16개다(AudioManager Inspector `_maxConcurrentSfx`, 테스트로 조정).
같은 클립은 동시에 최대 3개까지 재생하고, 같은 클립의 직전 재생 시작 뒤 약 0.05초 안에 온 요청은 재생하지 않는다. 같은 클립 판정은 오디오 파일 기준이라 같은 파일을 나눠 쓰는 유닛들은 이 한도를 함께 쓴다.
SFX는 「일반」과 「우선」으로 나뉜다. 특수 공격 유닛의 공격음과 방어 타워 공격음이 「우선」이며, 유닛별 우선 여부는 SoundConfig 항목에서 정한다. 전체 한도가 찬 상태에서 우선 요청이 오면 재생 중인 일반 SFX 가운데 가장 먼저 시작한 것을 멈추고 재생한다. 일반 요청이거나 재생 중인 SFX가 모두 우선이면 새 요청을 재생하지 않는다.
위 판단은 각 화면이 로컬에서 한다(규칙 14).

승인된 세부(2026-11-02):
- 「우선」 SFX도 같은 클립 최대 3개 · 최소 간격 약 0.05초 제한을 똑같이 받는다. 우선은 전체 한도에서만 앞선다.
- 일반 SFX를 멈출 때는 「딱」 소리가 나지 않도록 아주 짧은 페이드(수십 ms — 값은 청취로 정한다)로 줄인 뒤 멈춘다.
- UI 효과음은 「일반」이다. UI 소리를 새로 만들 때 다시 정한다.
- 요청을 재생하지 않거나 일반 SFX를 멈춘 판단은 개발용 로그로 남긴다(형식은 [LogRules](../LogRules.md)).
- 조정 칸(AudioManager Inspector): 같은 클립 수 `_maxSameClipConcurrent`(3) · 같은 클립 최소 간격 `_minSameClipIntervalSec`(초, 0.05) · 끊을 때 페이드 `_evictFadeOutSec`(초, 0.03 — 구현 초기값, 청취 전). *(2026-11-03 추가 — 코드에 노출된 칸 이름. 동작 변경 없음)*

*(2026-11-02 개정 — 사용자 승인([효과음 task Plan](../_Tasks/2026-11-02/13_39_unit-attack-sfx-tiering/Plan.md) 9-1 · Q-15~Q-18 · Q-20). 종전: 「동시에 재생 가능한 최대 SFX 개수는 8개다. 한도 초과 시 새 SFX 재생 요청을 무시한다(드랍). 이 값은 AudioManager Inspector의 `_maxConcurrentSfx`에서 조정한다.」 코드 반영은 커밋 `167410e8`, 씬 저장값 16은 2026-11-03 1회성 메뉴 실행(미커밋). 사용자 테스트 PASS(범위 한정 — 짧은 전투에서 같은 클립 간격 판단만 실행 관측)이며 **큰 전투(같은 클립 다수 · 혼합 · 우선 끊기) 실기는 미검증**이다 — 같은 Plan 17절. 2026-11-03 갱신, 종전 「위 문장은 승인된 목표 동작이며, AudioManager 코드 · 씬 값 반영은 같은 task에서 구현 진행 중이다.」)*

**규칙 14. 멀티플레이 SFX 동기화 금지**
SFX는 각 클라이언트가 자신의 화면에서 발생하는 이벤트에 맞춰 로컬에서만 재생한다.
네트워크를 통한 SFX 동기화는 하지 않는다.

**규칙 15. VFX+SFX 쌍 호출 규칙**
VFX와 SFX가 동시에 재생되어야 하는 경우, 같은 메서드 내에서 두 매니저를 연달아 호출한다.

```csharp
// 올바른 예 — 같은 호출 지점에서 연달아 호출
EffectManager.Instance?.PlayUnitAttack(type, pos, rot);   // VFX
AudioManager.Instance?.PlayUnitAttackSfx(type);           // SFX

// 금지 — 한 매니저만 호출하거나 서로 다른 위치에서 호출
EffectManager.Instance?.PlayUnitAttack(type, pos, rot);   // SFX 누락
```

VFX가 있는 모든 이펙트에는 대응하는 SFX 호출이 바로 아래 줄에 있어야 한다.
VFX 또는 SFX 중 하나만 재생하는 경우에도 나머지를 주석으로 명시한다.
EffectManager는 오디오를 모르므로(규칙 1) 짝 호출은 EffectManager를 부르는 쪽에서 한다. 방어 타워 공격음: 서버 투사체 타워는 `ProjectilePresentationPresenter`의 발사 신호 자리, 즉발 타워는 `HitPresentationQueue`의 공격 스냅샷 재생 자리. 클립이 아직 없으면 호출 줄 위 주석에 「미제작」을 적는다. *(2026-11-03 추가 — 사용자 승인(타워 개편 Plan 9절 S-2). 현재 타워 공격음 칸은 비어 있어 두 자리 모두 무음이다)*

**규칙 16. SFX 클립별 볼륨 조절**
SFX 클립은 글로벌 SFX 채널 볼륨과 별개로 클립별 기준 볼륨(`volume`, 0~1)을 가진다.
SoundConfig의 각 SFX 엔트리(UnitSoundEntry, BuildingSoundEntry, TowerAttackSoundEntry 등)에 `attackVolume`, `deathVolume` 등 항목별 볼륨 필드를 포함한다. *(2026-11-03 — 엔트리 예시에 `TowerAttackSoundEntry` 추가, 타워 개편 Plan 9절 S-3. 종전 괄호: 「UnitSoundEntry, BuildingSoundEntry 등」)*
UI SFX 엔트리(UiSoundEntry)도 동일하게 `volume` 필드를 포함한다.
실제 재생 시 `AudioSource.volume = clipVolume`으로 적용하며, AudioMixer SFX 채널 볼륨과 곱해진 최종 볼륨으로 출력된다.
이 방식으로 SFX 제작 단계에서 에셋별 밸런스를 Inspector에서 직접 조정할 수 있다.

**규칙 17. AudioMixerGroup 연결**
BGM AudioSource(A/B 채널 모두)는 BGM AudioMixerGroup에, SFX 풀에서 생성하는 모든 AudioSource는 SFX AudioMixerGroup에 연결해야 한다.
MixerGroup이 연결되지 않으면 해당 채널의 볼륨 제어가 적용되지 않는다.
`Initialize()` 내에서 `_bgmGroup` 또는 `_sfxGroup`이 null이면 각각 `GameLog.Dev.Warn`으로 개발 경고를 기록한다.

---

## 볼륨 규칙

**규칙 18. 볼륨 채널 구성**
오디오는 아래 3개 채널로 분리 관리한다.

| 채널 | Exposed Parameter 이름 | 제어 범위 |
|------|----------------------|----------|
| Master | `MasterVolume` | 전체 볼륨 |
| BGM | `BGMVolume` | BGM만 |
| SFX | `SFXVolume` | SFX만 |

AudioMixer의 Exposed Parameters를 통해 AudioManager가 각 채널 볼륨을 설정한다.

**규칙 19. 볼륨 값 범위 및 dB 변환**
볼륨은 UI 슬라이더와 PlayerPrefs에서 0~1 범위의 float로 관리한다.
AudioMixer에 적용할 때는 dB로 변환한다.

```csharp
float dB = Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;
// 0.0001 하한을 두어 Log10(0)으로 인한 -Infinity 방지
```

**규칙 20. 볼륨 초기값**
저장된 PlayerPrefs 값이 없는 경우 기본값은 1.0이다.

**규칙 21. 볼륨 저장 및 로드**
볼륨 설정은 PlayerPrefs에 저장하여 게임 재시작 후에도 유지된다.

| 채널 | PlayerPrefs 키 |
|------|---------------|
| Master | `"MasterVolume"` |
| BGM | `"BGMVolume"` |
| SFX | `"SFXVolume"` |

`Initialize()` → 저장된 값 로드 → AudioMixer 적용.
`SetXxxVolume()` → AudioMixer 적용 → `PlayerPrefs.Save()` 즉시 호출.

**규칙 22. 볼륨 설정 UI 위치**
볼륨 슬라이더(Master/BGM/SFX)는 아래 두 곳에 모두 배치한다.

| 씬 | UI 위치 |
|----|---------|
| Lobby.unity | 로비 설정 패널 (별도 구현) |
| Game.unity | InGameSettingsUI의 사운드 버튼 → 볼륨 조절 패널 |

두 UI 모두 동일한 PlayerPrefs 키를 읽고 쓰므로, 어느 씬에서 설정해도 다른 씬에 자동 반영된다.

**규칙 23. 볼륨 컨트롤 버튼 구성**
Master/BGM/SFX 슬라이더 외에, 볼륨 컨트롤 영역(VolumeButtonContainer)에 아래 4개 버튼을 배치한다.

| 버튼 | 동작 |
|------|------|
| 전체 소리켜기 | 음소거 상태를 해제한다 (소리 켜짐 상태로 전환) |
| 전체 음소거 | 음소거 상태로 전환한다 |
| 초기화 | Master/BGM/SFX 슬라이더를 모두 100(1.0)으로 리셋한다 |
| 뒤로 | 볼륨 컨트롤 영역을 닫고 이전 화면으로 복귀한다 |

이 버튼 구성은 규칙 22에서 정의한 볼륨 슬라이더 UI 두 위치(Lobby 설정 패널의 사운드 탭, Game.unity InGameSettingsUI의 사운드 버튼 → 볼륨 조절 패널)에 **동일하게 적용**한다.

**규칙 24. 전체 소리켜기 / 전체 음소거 버튼 상호 배타 표시**
"전체 소리켜기"와 "전체 음소거" 버튼은 상호 배타적으로, 항상 둘 중 하나만 표시된다.

| 현재 상태 | 표시되는 버튼 |
|-----------|--------------|
| 소리 켜짐 | 전체 음소거 |
| 음소거 | 전체 소리켜기 |

버튼 표시/숨김은 SetActive가 아닌 CanvasGroup으로 처리한다(UI 공통 규칙 5 준수).
즉, 전체 음소거 버튼을 누르면 음소거 상태로 전환되며 그 자리에 "전체 소리켜기" 버튼이 표출되고, 다시 누르면 반대로 전환된다.

**규칙 25. 초기화 버튼 동작**
초기화 버튼을 누르면 Master/BGM/SFX 슬라이더가 모두 100(1.0)으로 리셋된다(규칙 20의 기본값과 동일).

**규칙 26. 음소거 상태에 따른 슬라이더 색상**
슬라이더 색상으로 현재 음소거 여부를 시각적으로 구분한다.

| 상태 | 슬라이더 색상 |
|------|--------------|
| 소리 켜짐 | 초록색 |
| 음소거 | 빨간색 |

**규칙 27. 음소거 내부 구현 (저장값 보존형)** (2026-07-09 확정)
음소거는 슬라이더 값 0 처리가 아니라 **별도 mute 플래그 + Master 채널 무음 강제** 방식으로 구현한다.

- AudioManager는 `bool _muted` 플래그를 보유하고, PlayerPrefs 키 `"Muted"`(0/1)로 영속화한다(규칙 21과 동일한 저장/로드 패턴).
- 공개 API: `SetMuted(bool)` / `IsMuted()` / `ResetAllVolumes()`.
- **뮤트 시**: 저장된 논리 볼륨값(Master/BGM/SFX PlayerPrefs)은 **변경하지 않고**, **Master 채널만 -80dB(`MutedDb`)** 로 눌러 전체 무음 처리한다. BGM/SFX의 논리 볼륨값은 그대로 보존되므로 언뮤트 시 원래 소리가 그대로 복원된다.
- **언뮤트 시**: 저장된 논리 볼륨값을 다시 적용하여 원래 출력을 복원한다.
- **자동 언뮤트**: 뮤트 상태에서 사용자가 어느 슬라이더든 조작하거나 초기화(`ResetAllVolumes`)를 누르면 뮤트가 우선 해제된다.
- 무음(-80dB)과 볼륨 dB 변환은 공통 헬퍼 `ApplyDb(param, dB)`를 통해 적용하여 `SetFloat` 실패 진단 로깅 경로(규칙 17·2026-07-08 교훈)를 공유한다.
- UI에서 프로그램적으로 슬라이더 값을 동기화할 때는 `Slider.value =`(onValueChanged 발화 → 자동 언뮤트 부작용)가 아닌 `SetValueWithoutNotify`를 사용해야 뮤트 상태를 보존한다.
