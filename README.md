# DIMEncode

Windows x64용 오프라인 MP4 압축 개발판. [PRD](docs/PRD.md) · [검증 기록](docs/DIMEncode/results.md) · [배포 조건](licenses/README.md)

## 빌드와 실행

.NET 10 SDK로 저장소 루트에서 실행한다. 최초 복원은 NuGet 접근이 필요하다.

```sh
dotnet build -c Release
dotnet run --project tests/DIMEncode.Tests -c Release
dotnet publish src/DIMEncode.App -c Release --self-contained false -o publish
python scripts/check-release.py publish
```

Windows에 .NET 10 Desktop Runtime x64가 필요하다. 위 검사는 엔진을 넣기 전 앱 전용 파일과 고지를 검사한다. 로컬 테스트에는 별도 신뢰된 FFmpeg와 FFprobe를 publish/engine/ffmpeg.exe 및 publish/engine/ffprobe.exe로 배치하고 publish/DIMEncode.exe를 실행한다. 시스템 PATH는 사용하지 않는다. libsvtav1과 libvmaf의 float_ssim 기능이 필요하다. 상업용 설치 패키지는 라이선스 검토 후 별도 구성한다.

파일이나 폴더를 추가하고 압축 시작을 누른다. 기본 결과는 원본 옆 compressed 폴더에 저장된다. 검증 또는 저장 실패 사유는 상태를 클릭해서 확인한다. 중지 후 시작하면 현재 세션의 취소·대기 작업을 재개한다.

## 통합 테스트

테스트용 7초 영상은 로컬 FFmpeg로 생성한다. 엔진 디렉터리와 영상 경로를 테스트에 전달한다. 인자가 없으면 모의 대기열 검사만 수행한다.

```sh
ffmpeg -n -f lavfi -i testsrc2=size=320x240:rate=24:duration=7 -f lavfi -i sine=d=7 -c:v mpeg4 -q:v 1 -c:a aac fixture.mp4
dotnet run --project tests/DIMEncode.Tests -c Release -- /absolute/path/to/bin fixture.mp4
```

## 프로젝트 하네스

AGENTS.md 및 CLAUDE.md가 저장소 내부의 dimencode 절차를 가리킨다. Node.js와 Bash로 설정을 검사한다.

```sh
node .agents/skills/myharness/scripts/harness-intake.mjs verify --orchestrator dimencode
node .agents/skills/myharness/scripts/harness-intake.mjs place --verify --orchestrator dimencode --runtime claude
node .agents/skills/myharness/scripts/harness-intake.mjs place --verify --orchestrator dimencode --runtime codex
```

## 라이선스

DIMEncode 자체 코드는 [MIT 라이선스](LICENSE)로 제공합니다. 상업적 사용과 수정, 재배포가 가능하며 소프트웨어의 사본 또는 상당 부분에 저작권 및 허가 고지를 포함해야 합니다. FFmpeg, 하네스 등 [외부 구성요소](licenses/README.md)에는 각자의 라이선스가 적용됩니다.

## Windows 엔진 포함 내부 테스트

[빌드 안내](scripts/windows-engine/README.md)에 따라 소스부터 빌드해 앱과 엔진을 한 폴더에 구성할 수 있다. 현재 앱 입력은 단일 8비트 SDR H.264, MPEG-4 Part 2 또는 AV1 영상과 선택적 AAC 오디오로 제한한다. 회전 등 검증하기 어려운 입력은 건너뛴다. 정식 배포 검사는 계속 앱 전용으로 유지한다.
