# DIMEncode

> **배포 보류** · 코덱 권리 미확인으로 기존 ZIP은 출시용으로 사용할 수 없다. [선정 검토](docs/DIMEncode/codec-distribution.md)를 참조한다. 기존 엔진 재현은 내부 시험에서만 DIMENCODE_INTERNAL_TEST_ONLY=1 환경 변수로 구분한다.

Windows 11 22H2 이상 x64용 오프라인 MP4 압축 개발판. [PRD](docs/PRD.md) · [검증 기록](docs/DIMEncode/results.md) · [배포 조건](licenses/README.md)

## Windows용 내부 검증판

Windows 11 22H2 이상 x64의 .NET Framework 4.8.1과 Media Foundation을 사용한다. ZIP 전체를 풀고 DIMEncode.exe를 실행한다. 별도 Go, FFmpeg 설치는 필요 없다. Windows N 등 미디어 기능이 없는 환경은 지원하지 않는다.

현재 입력 범위는 고정 프레임률의 단일 H.264 8비트 SDR 영상과 선택적 AAC가 있는 일반 MP4다. 회전, 자막, 가변 프레임률, 조각화 MP4, 64비트 청크 오프셋 등은 지원하지 않는다. 영상 인코딩과 중간 MP4 기록은 DIMEncode 자체 구현이다. 입력과 결과 디코딩은 Windows Media Foundation을 호출한다. AAC 트랙 복사·최종 MP4 조립에는 mp4ff, 품질 측정에는 libvmaf를 사용한다. 현 인코더는 정지 장면에 적합하며 움직임이 많은 입력은 절감 기준을 통과하지 못할 수 있다. 지원하지 않는 환경에서는 다른 코덱으로 자동 전환하지 않는다.

[빌드 및 시험 방법](scripts/windows-engine/README.md) · [엔진 구성](docs/DIMEncode/store-engine-options.md)

파일이나 폴더를 추가하고 압축 시작을 누른다. 기본 결과는 원본 옆 compressed 폴더에 저장된다. 실패 사유는 상태를 클릭해서 확인한다. 중지 후 시작하면 현재 세션의 취소·대기 작업을 재개한다.

## 프로젝트 하네스

AGENTS.md 및 CLAUDE.md가 저장소 내부의 dimencode 절차를 가리킨다. Node.js와 Bash로 설정을 검사한다.

```sh
node .agents/skills/myharness/scripts/harness-intake.mjs verify --orchestrator dimencode
node .agents/skills/myharness/scripts/harness-intake.mjs place --verify --orchestrator dimencode --runtime claude
node .agents/skills/myharness/scripts/harness-intake.mjs place --verify --orchestrator dimencode --runtime codex
```

## 라이선스

DIMEncode 자체 코드는 [MIT 라이선스](LICENSE)로 제공합니다. 상업적 사용과 수정, 재배포가 가능하며 소프트웨어의 사본 또는 상당 부분에 저작권 및 허가 고지를 포함해야 합니다. mp4ff, libvmaf, 하네스 등 [외부 구성요소](licenses/README.md)에는 각자의 라이선스가 적용됩니다.
