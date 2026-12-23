# Windows 11 x64 내부 시험판

> **배포 보류** · 코덱 권리 미확인으로 기존 ZIP은 출시용으로 사용할 수 없다. [선정 검토](../../docs/DIMEncode/codec-distribution.md)를 참조한다. 기존 엔진 재현은 내부 시험에서만 DIMENCODE_INTERNAL_TEST_ONLY=1 환경 변수로 구분한다.

기존 FFmpeg 기반 스크립트는 이전 빌드 검토용이다. 새 빌드는 아래 경로만 사용한다. 이미 구성한 네이티브 정적 라이브러리를 재사용하려면 해당 빌드 디렉터리 절대 경로를 DEPS에 지정한다.

Debian 13에서 .NET SDK 10, Mono, Python 3.11 이상, Go 1.24 이상, MinGW-w64 POSIX GCC/G++ 14, xxd, NASM, CMake, Ninja, Meson, pkg-config, curl, tar, zip 및 unzip이 필요하다. Debian 패키지의 Go 라이선스는 GO_NOTICE로 지정한다. 일반 Go 배포판은 기본 GOROOT/LICENSE를 사용한다. 빌드 의존성 다운로드는 개발 PC에서만 이뤄진다.

```bash
export GO_NOTICE=/usr/share/doc/golang-1.24-go/copyright
bash scripts/windows-engine/bundle.sh /tmp/DIMEncode-store-internal.zip
```

압축을 풀고 DIMEncode 폴더의 앱을 실행한다. 서명되지 않은 내부 ZIP이며 MSIX가 아니다. 별도의 엔진 설치는 필요 없다. 자체 코드에는 MIT가 적용된다. 외부 구성요소 고지는 licenses에 있다.

## 개별 단계 및 테스트

```bash
repo=$PWD
export DEPS=$(mktemp -d)
(cd "$DEPS" && bash "$repo/native/store/deps.sh")
bash scripts/build-store.sh /tmp/dimencode-test
bash scripts/windows-engine/test-wine.sh /tmp/dimencode-test sample-h264-aac.mp4 unsupported.mp4
```

Wine 10과 초기화된 prefix 및 Z: 드라이브를 사용한다. 테스트 영상은 고정 프레임률 H.264와 AAC이며 5% 이상 압축 가능한 파일을 사용한다. 마지막 인자는 생략 가능하다. Windows 11에서는 빌드한 tests/DIMEncode.Tests/bin/Release/net481/DIMEncode.Tests.exe에 engine 폴더와 영상 경로를 전달한다. Windows N에서 Media Foundation이 없으면 실행에 실패할 수 있다.

모의 도구 계약 테스트는 scripts/test-store.sh, MP4 시각 검사와 Go 빌드는 native/mp4/build.sh에서 수행한다. Go 라이브러리와 네이티브 소스는 고정된 해시를 검사한다. DEPS 재사용 시 해당 정적 라이브러리 자체를 신뢰해야 한다.

## Windows 11 Media Foundation 확인

내부 시험용 PowerShell에서 다음 명령으로 원본 H.264/AAC 영상 한 개에 대한 첫 시도와 디코딩 및 화질 측정을 확인한다. 임시 결과를 정리하며 품질 합격 여부와 재시도는 앱 테스트에서 확인한다.

```powershell
.\scripts\test-h264.ps1 -Package .\DIMEncode -InputMp4 .\sample.mp4
```

이전 AV1 빌드의 engine 폴더와 섞지 않는다. H.264 출력은 자체 인코더가 생성하며 디코딩에는 운영체제의 Media Foundation이 필요하다.

현재 [무료 배포 검토](../../docs/DIMEncode/worldwide-free-review.md) 대상의 고지 원문 10개는 native/store/notices.sha256으로 검증한다. GO_NOTICE에는 검토한 Debian Go 패키지 고지 파일을 지정한다. 다른 버전 또는 도구로 전환할 때는 새 의존성과 고지 내용을 검토한 뒤 해당 해시를 갱신한다.
