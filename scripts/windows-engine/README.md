# Windows x64 엔진 빌드

개발 및 내부 시험 전용이다. Windows Desktop Runtime 10 x64가 설치된 PC에서 전체 폴더를 풀고 DIMEncode.exe를 실행한다. 별도 FFmpeg 설치는 필요 없다. 재배포 전 [권리 검토](../../docs/DIMEncode/engine-review.md)를 완료해야 한다.

## Linux에서 빌드

Debian 13, .NET SDK 10, Python 3.11 이상, MinGW-w64 POSIX GCC/G++ 14, xxd, NASM 2.16, CMake 3.31, Ninja 1.13, Meson 1.12, pkg-config, make, curl, tar, sha256sum을 사용했다. MinGW 설치 시 mingw-w64-common 및 gcc-mingw-w64-base 패키지의 저작권 파일도 필요하다. 경로에 공백이 없는 새 작업 폴더에서 빌드한다. 각 소스는 sources.lock에 고정한 SHA-256과 대조한다.

저장소 루트에서 실행한다.

```bash
set -eu
repo=$PWD
work=$(mktemp -d)
(cd "$work" && bash "$repo/scripts/windows-engine/build.sh")
dotnet build -c Release
dotnet publish src/DIMEncode.App -c Release --self-contained false -o "$work/app"
python3 scripts/windows-engine/package.py "$work" "$work/app" "$work/DIMEncode-internal"
echo "$work/DIMEncode-internal"
```

오프라인 재빌드 시 build.sh 뒤에 기존 sources 폴더 절대 경로를 인자로 준다. 빌드 도구와 .NET 참조 패키지는 미리 준비한다. 개발 패키지에는 실행 파일 두 개, 앱, 고지, 소스 아카이브 4개, 엔진 빌드 스크립트, 설정 헤더, 체크섬이 들어간다. 빌드 머신의 경로가 설정 헤더에 기록될 수 있다. SHA256SUMS는 손상 확인용이며 발행자 서명은 제공하지 않는다.

## 검증

Windows에서 신뢰하는 패키지만 대상으로 `python scripts/windows-engine/verify.py C:\path\DIMEncode-internal`을 실행한다. Wine을 쓰면 폴더 뒤에 wine64 실행 경로를 지정한다. 실제 영상 검증은 루트 README의 샘플과 H.264/AAC 영상으로 진행한다. 세 번째 영상 인자는 MP3 오디오가 든 거부용 MP4이다.

```bash
ffmpeg -n -i input.mp4 -t 1 -c:v copy -c:a libmp3lame unsupported.mp4
bash scripts/windows-engine/test-wine.sh "$work/DIMEncode-internal" input.mp4 unsupported.mp4
```

테스트용 MP3 제작은 별도 호스트 FFmpeg를 사용한다. Wine 검사는 Linux .NET 테스트에서 Windows 엔진을 실행한다. 실제 Windows WPF 화면과 설치 프로그램 시험은 별도로 진행해야 한다.
