# Hexiege work 전투 동기화 테스트 보고 (2026-12-27)

```text
[환경]
- PC/워크트리: goro, D:\Projects\Hexiege\Hexiege-qa-1221 (work), 격리 체크아웃 D:\Projects\Hexiege\Hexiege-work-test-1227 (detached)도 생성
- 커밋: 834644c51896ea915015cbc0c02c9f11dc515117 (origin/work와 동일, fetch 확인)
- Unity: 6000.3.5f2, Game 씬 _serverCombatPipelineMode=2 (ResultPresentation)
- 기기: SM-N971N (Android 12), SM-S901N (Android 16) 둘 다 adb device 상태
- 설치본: 두 기기 모두 0.1.0 (versionCode 2001), 2026-12-27 03:57 설치, 새 업로드 키 서명 (SHA-1 9C:19:FB:A8:B7:FE:5E:84:2B:1A:CD:4F:51:58:DE:F5:3B:3F:D6:5A)

[배치 fixture 회귀]
- 실행: Unity -batchmode -nographics -quit -executeMethod Hexiege.Editor.Combat.RunUnitActionSelfValidation.Run
- 시간: 2026-12-27 23:30:46~23:36:00 KST, 로그 regression-qa.log (299,696,213바이트, goro D:\Projects\Hexiege\work-test-1227)
- 결과: PASS. [UAS-AUTH-PRESENT], [UAS-DIAG] (25종 manifest 포함), [UAS-DIAG][PRODUCTION-TIMELINE], [UAS-DIAG][C2-AUTHORITY], [UAS-DIAG][C3-PRESENTATION-SHADOW], [UAS-DIAG][BLOOM-HEAL-TIMELINE] self-validation PASS
- 종료: 로그 마지막 "Exiting batchmode successfully now!" 확인 (이전 12-22 실행과 달리 정상 종료)
- 격리 체크아웃 첫 실행은 복사 중단된 Library로 컴파일 오류가 나 폐기했고, qa 워크트리에서 재실행한 결과만 사용함

[두 대 Host/Client 실기]
- 미검증. work 빌드를 두 기기에 설치하지 못함
- 이유: work ProjectSettings는 구 keystore(hexiege-release.keystore, alias hexiege)와 versionCode 1을 가리키고, 설치본은 새 업로드 키 서명 + versionCode 2001이라 덮어설치가 안 됨. 같은 서명으로 빌드하려면 새 업로드 키 비밀번호를 사용자가 직접 입력해야 하고, 디버그 서명으로 바꾸면 기존 앱 삭제(데이터 소실)가 필요함
- 따라서 연결(로비→Relay DTLS→Game 씬), 모드 2/3 경기, 역할 교대, 대표 3종(RhinoBreaker 1.05초, LittleKnight 0.25/1.15초, Tank 투사체) 양쪽 HP·시점 대조, [TIMED-QUEUE] 로그 대조, 25종 실기, Legacy 복귀는 전부 미검증
- 설치본(main 계열로 추정)으로 접속만 확인하는 것은 work 코드 검증이 되지 않아 하지 않음

[다음 단계]
- 사용자가 새 업로드 키 비밀번호를 입력해 work 빌드를 만들거나, 기존 앱 삭제 후 디버그 빌드 설치를 승인하면 두 대 테스트를 이어서 진행 가능
```

- 보고서 UTF-8 엄격 디코딩 확인 후 work 브랜치에 푸시함
- 핵심 문서와 StatsReference는 의도적으로 갱신하지 않음
- 로컬 수정은 건드리지 않음
