# Muse 테스트 보고 — work 브랜치 전투 동기화 통합 (코덱스 전달용)

작성: Muse, 2026-12-21 18:03 KST
대상: `work` `f10c6999` "Integrate combat attack correlation and server hit admission"
(origin/work 동일, main보다 1 ahead / 26 behind, 기준점 `b5621fb5`)
지시문: `Assets/_Project/Docs/_Tasks/2026-12-19/12_28_combat-sync-integration/Plan.md` + `Research.md`

## 코덱스에게

- 이 보고서는 work 브랜치 작업물에 대한 Muse의 테스트 결과다. 밸런싱 새 설계가 아니라 전투 동기화 통합이라 밸런싱 테스트는 하지 않았다.
- 아래 "발견한 문제 1"은 코드 수정이 필요한 항목이다. main에도 같은 코드가 있으니 수정 시 양쪽 반영 여부를 확인할 것.
- GUI/실기기 항목은 SSH 무화면 환경이라 관측 불가였다. PASS로 간주하지 말 것.
- main 병합은 하지 않았다. 병합 여부는 사용자 결정 대기 중이다.

## 결론

- **전체 회귀 PASS** — 임시 워크트리 `Hexiege-qa-1221`에서 work 체크아웃, Unity 6000.3.5f2 배치 `RunUnitActionSelfValidation.Run`, 종료 코드 0, `error CS` 0건.
  로그: `D:\Projects\Hexiege\work-regression2-20261221.log` (약 300MB)
  - 25종 경로 분류 PASS: timed=16, projectile=7, wave=1, heal=1
  - C2 권위, C3 표현, 프로덕션 타임라인, BloomFairy SeparateHeal 등 self-validation PASS 다수 (PASS 문자열 253건)
- **main 병합 상태도 PASS** — 충돌 없음(merge-tree 확인). 임시 워크트리에서 main 병합 후 전체 회귀 재실행, 종료 코드 0.
  로그: `D:\Projects\Hexiege\work-merged-regression-20261221.log`
  테스트용 병합 커밋은 되돌렸고 work 브랜치는 `f10c6999`로 복원했다. 이 보고서 커밋 외에 work에 추가한 것은 없다.

## 발견한 문제

1. **회귀 스위트가 코덱스 런타임 파이썬 경로에 하드코딩됨 (수정 필요)**
   - `RunUnitActionSelfValidation.cs:817`이 `~/.cache/codex-runtimes/.../python.exe`를 직접 실행한다.
   - 2026-12-19 캐시 정리로 그 파일이 없어, 첫 실행이 Pistoleer 타이밍 분석 단계에서 예외로 중단됐다 (ASSAULT/SNIPER 타임라인 PASS 이후).
   - main에도 같은 코드가 있다.
   - 테스트 환경에서는 정션(junction)으로 Python312를 연결해 우회한 뒤 PASS를 확인했다. 우회는 환경 조치일 뿐 코드 수정이 아니다.
   - 근본 수정 제안: PATH의 `python` 사용 또는 경로 탐색으로 바꿀 것. 캐시 경로가 다시 정리되면 같은 실패가 재발한다.
2. **지시문상 남은 게이트 그대로 (미검증)**
   - 전체 경기 권위·단일 표현 전환 미완.
   - 25종 멀티 실기·역할 교대(Host/Client) 미검증. SSH 무화면이라 Host/Client 실기 실행과 화면 표현 확인이 불가했다.

## 비고

- `Hexiege-main` 워크트리는 main `f2bb88d3` 체크아웃 상태이며 로컬 수정은 보존했다. 이 보고서는 qa 워크트리에서 work 브랜치에 커밋했다.
- 임시 워크트리의 Unity 자동 생성 파일 수정(packages-lock 등)은 커밋하지 않았다.
