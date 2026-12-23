# DIMEncode 배포 권리 검토 · 2026-12-23

검토 대상은 e1dacf3 및 작업 중인 움직임 탐색 변경, Windows x64 내부 시험판의 빌드 경로다. 공개 출시 보류를 유지한다. 소스와 고지 구성에서 특정 침해를 확인하지 못했으며, 독립 저작 여부 감정이나 국가별 특허 분석, 최종 ZIP 검증은 수행하지 않았다.

## 저작권과 배포 조건

- 자체 코드에는 루트 LICENSE의 [MIT 조건](https://opensource.org/license/mit)이 적용된다. 상업 이용과 판매를 허용하며 사본 또는 상당 부분에 저작권·허가문을 유지한다. 앱 프로젝트는 이를 복사한다. native/avc에서 x264 또는 OpenH264 링크나 직접 참조는 발견하지 못했다. 외부 구현과의 소스 유사성 및 기여자의 권리 귀속은 별도 확인 대상이다.
- native/mp4/build.sh는 Eyevinn mp4ff 커밋 5d6ee75964a92673a580175e08194656caad2f6c를 사용한다. [mp4ff 공개 정보](https://pkg.go.dev/github.com/Eyevinn/mp4ff)와 저장소의 MIT 표기가 일치한다. 고정 커밋 원문은 웹에서 직접 확인하지 못했다. 빌드 시 추출하는 LICENSE와 bits·mp4 유래 코드의 추가 고지를 함께 유지한다.
- native/store/codec.cpp는 정적 링크한 libvmaf에서 vmaf_v0.6.1을 로드한다. [Netflix 라이선스](https://github.com/Netflix/vmaf/blob/master/LICENSE)는 바이너리 배포 시 저작권·조건·면책문 재현을 요구한다. 특허 허여는 기여 관련 범위로 한정된다. 고정 소스 cf677ba에서 해당 모델 파일의 적용 조건과 libsvm 등 추가 고지를 최종 구성과 대조한다. 모델의 별도 이용료나 금지 조건이 확인된 것은 아니다.
- Go 표준 라이브러리, MinGW-w64, GCC 및 pthread 정적 링크 부분은 실제 도구 버전, 링크 결과, 런타임 예외 적용 근거와 동봉 고지를 맞춘다. native/store/NOTICE.txt의 Go 1.24.4 표기와 달리 native/mp4/build.sh는 로컬 도구 버전을 강제하지 않는다.
- scripts/build-store.sh의 현행 배포 경로에 FFmpeg 동봉 단계는 없다. scripts/test-native-avc.py는 외부 FFmpeg로 검사한다. 과거 ZIP 및 개발용 하네스가 포함된 소스 배포는 별도 범위다.

## 검사 결과와 출시 전 확인

native/store/notices.sha256의 10개 항목 중 LICENSE, native/store/NOTICE.txt, docs/DIMEncode의 h264-notices-supplement.txt와 vmaf-notices-draft.txt, licenses/review/VMAF-LICENSE를 대조했다. 5개 모두 Git 원본과 일치하고 현재 Windows 작업 사본은 CRLF로 달라졌다. LF로 되돌린 바이트가 모두 일치했다. 이 중 VMAF 원문은 실제 패키지에서 아카이브로부터 추출한다. 나머지 4개를 Windows 사본에서 그대로 복사하면 check-engine.py의 해시 검사가 실패한다. 원문 해시를 유지하고 LF 체크아웃으로 패키징한 뒤 전체 고지와 실제 바이너리를 검사한다. 해시만으로 미등록 의존성을 판정할 수 없다.

[Microsoft Store 정책 11.2](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies)는 제품과 등록 정보의 권리를 요구한다. 출시용 아이콘, 스크린샷 속 영상, 설명에 쓰는 제3자 자료도 권리 증빙을 확보한다.

## AVC 특허와 문의 초안

native/store/codec.cpp는 Media Foundation Source Reader로 디코딩하고 AvcOutput으로 인코딩한다. 기존 Sink Writer 전제의 문의는 폐기한다. [Via Licensing Alliance의 AVC 안내](https://www.via-la.com/licensing-programs/avc-h-264/)는 PC 소프트웨어와 일부 로열티 기준을 설명한다. 무료 앱의 계약 면제나 실제 납부 의무는 단정할 수 없다. 배포자, 국가, 무료·유료 여부, 예상 수량을 확정한 뒤 아래 문안으로 적용 범위를 확인한다. 외부 발송은 하지 않았다.

> We plan to distribute an offline Windows desktop application that includes our own H.264/AVC encoder. It uses Windows Media Foundation for decoding, remuxes MP4 with mp4ff and copies AAC samples. Users, including businesses, process local files. We do not distribute their videos. Which AVC licensing, notice, reporting and royalty terms apply to the publisher for free and paid distribution, including via Microsoft Store? Please distinguish any royalty thresholds from the obligation to obtain a license and specify territorial coverage and how downloads and updates are counted.
