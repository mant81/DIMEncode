# Windows H.264 무료 배포 검토

> **이전 Windows 인코더 시험판 기록** · 아래 문의 초안은 현재 제품에 사용하지 않는다. 현행 빌드는 자체 AVC 인코더를 동봉한다. [현재 배포 권리 검토와 문의 문안](copyright-review.md)을 참조한다.

범위는 Microsoft Store 전 세계 무료 배포, 광고와 인앱 결제 없음, DIMEncode 자체 소스 MIT다. 로컬에서 사용자가 선택한 파일을 처리하며 서비스가 영상을 전달하지 않는다. 검증본 DIMEncode-H264-notices-internal.zip의 SHA-256은 `d6c500fc6701b2ad13de8d9a30a25ae6237aaacf88183f1f182a94b224ff1cdf`이다.

## 확인한 내용

- 파일 19개 체크섬 통과. 자체 MIT와 고지 9개를 native/store/notices.sha256에 기록했다. 10개를 하나씩 잘라 다시 검사했고 모두 차단됐다. 빌드 환경과 라이브러리 변경 시 원문, 버전, 바이너리 의존성을 다시 대조하고 검토한 변경만 반영한다. 고지 해시는 누락된 미등록 의존성을 탐지하지 못한다.
- mp4ff와 bits, mp4의 MIT 원문, libvmaf와 libsvm 원문, 추가 고지, Go 및 컴파일러 패키지 고지를 확인했다. Go 1.24.4 런타임의 memmove에 쓰인 Lucent 및 Vita Nuova 표기와 X11 허가문은 go-copyright.txt에 있다. 해당 Debian 빌드 고지와 Go 원문을 함께 유지한다.
- 영상 압축과 복원은 [Windows Media Foundation](https://learn.microsoft.com/windows/win32/medfound/h-264-video-encoder)을 사용한다. Windows 코덱 DLL을 포함하지 않는다. mp4ff에는 AVC 구성 정보와 SPS를 읽는 코드가 있다. AAC 샘플은 복사한다. Microsoft의 API 문서로 앱 배포자에 대한 AVC 특허 허여를 입증할 수는 없다.
- [Microsoft Store 정책 7.19 제11.2항](https://github.com/MicrosoftDocs/windows-dev-docs/blob/docs/hub/apps/publish/store-policies.md#112-content-including-names-logos-original-and-third-party)은 앱과 등록 자료에 사용 권리를 요구한다. 최신 계약 및 AVC 권리 관리 기관 페이지는 HTTP 403으로 직접 확인할 수 없었다. 무료 배포만으로 전 세계 면제 또는 납부 의무를 단정할 수 없다.

## 출시 전 서면 확인 요청 초안

Subject — AVC licensing for a free Windows application using only OS encoding and decoding

We plan to offer DIMEncode, a free offline desktop application for Windows 11, worldwide through Microsoft Store. There are no ads or in-app purchases. The application does not host, stream or distribute user videos. It invokes the Windows Media Foundation Source Reader and Sink Writer for AVC decoding and encoding. We do not ship an AVC encoder or decoder. Our bundled MP4 library parses AVC configuration records and sequence parameter sets and remuxes H.264 samples with copied AAC tracks. Our application code is MIT-licensed.

Does this distribution model require a separate AVC patent license, notices, reporting, or payments by the application publisher? Please distinguish the OS codec, the bundled MP4 parsing and remuxing code, and end-user use, including business use. Please identify the applicable terms, territories, exceptions, and any download thresholds. If the answer depends on other facts, please specify them.

## AVC 특허 적용 판단 근거 추가

- [Windows 운영체제 사용권 2024년 4월판 제14조 b항 사본](https://github.com/bflycomputer/vaur/blob/7507ed01318a664bbc0425b43e7cb42381f333aa/packages/safe/ttf-ms-win11-auto-local/recipe/license.rtf#L436)은 소비자의 개인적·비상업적 인코딩과 조건에 맞는 영상 디코딩을 명시한다. 제3자 보관본이며 최신판 또는 모든 지역 및 라이선스 채널의 동일 문구를 입증하지 않는다. 이 고지에서 제3자 앱 배포권을 도출할 수 없다.
- [Microsoft 공개 Windows 10 SDK 약관 56~58행](https://github.com/microsoft/win32metadata/blob/d6d7983138d82991cdaf76f855dc0ab3b70bb8a5/licenses/sdk_license.txt#L56-L58)의 AVC 고지는 다른 제품으로 허여가 확장되지 않는다고 설명한다. Windows 11 앱 배포자에게 직접 적용되는 계약으로 간주하지 않았다.
- [2013년 IETF 제출 초안 6.1절](https://datatracker.ietf.org/doc/html/draft-burman-rtcweb-h264-proposal-03#section-6.1)은 무료 인터넷 영상과 인코더·디코더 제품을 구분한다. 과거 수량 기준은 현행 계약이나 계약 체결 면제의 근거로 쓰지 않는다.
- native/store/codec.cpp는 Source Reader와 Sink Writer를 호출한다. native/mp4/main.go는 SPS를 해석한다. 자체 코덱을 제공하지 않는 이러한 프로그램이 현행 AVC 계약의 제품 정의에 들어가는지 확인해야 한다. 웹사이트 접근 실패로 현행 계약의 제품 정의와 예외를 직접 확인하지 못했다. 이 사실 자체로 납부 의무나 침해가 발생하지 않는다.
