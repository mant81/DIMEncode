# Microsoft Store용 FFmpeg 대체안

> 현재 내부 시험판은 Windows H.264로 전환했다. 아래 AV1 설계는 이전 기록이다.

> 현재 구현 및 시험 기록은 [results.md](results.md)의 Store 검증판 항목을 참조한다. 아래는 후보 선정 당시의 기록이다.

Windows 11 x64와 .NET Framework 4.8.1에서 FFmpeg 및 FFprobe 동봉을 제외하는 설계 후보이다. 기존 제품과 배포 ZIP은 그대로 유지한다.

| 역할 | 후보와 확인 근거 | 출시 전 조건 |
|---|---|---|
| MP4 분석 및 조립 | [Eyevinn mp4ff](https://github.com/Eyevinn/mp4ff/tree/5d6ee75964a92673a580175e08194656caad2f6c) MIT | Go 1.24 이상으로 Windows x64 보조 EXE를 빌드하고 MIT 및 Go 런타임 고지를 포함한다. 사용자 Go 설치는 필요 없다. |
| 입력 디코딩 | [Windows Media Foundation](https://learn.microsoft.com/windows/win32/medfound/supported-media-formats-in-media-foundation) | OS API를 COM으로 호출한다. Windows N 등에서 사용 가능 여부를 검사한다. H.264/AAC 구현 자체의 재배포를 줄이며 제품의 특허 면책을 의미하지 않는다. |
| AV1 인코딩 | 기존 SVT-AV1 또는 [rav1e](https://github.com/xiph/rav1e) BSD-2-Clause | 두 후보 모두 AV1 특허 범위 검토가 필요하다. rav1e는 C API와 Windows 빌드 안내가 있다. 채택 시 Cargo 종속성별 고지가 필요하다. |
| 결과 디코딩과 품질 | 기존 dav1d 및 libvmaf 직접 호출 | 네이티브 DLL 연결, 파일별 고지와 AOM 조건 검토가 필요하다. VMAF와 SSIM 측정은 유지한다. |
| MP4 대안 | [go-mp4](https://github.com/abema/go-mp4/blob/master/box_types_av1.go) MIT | av01 및 av1C 구조와 박스 쓰기 기능을 확인했다. 샘플 조립 로직이 필요하다. |

[mp4ff 공식 예제](https://github.com/Eyevinn/mp4ff/blob/5d6ee75964a92673a580175e08194656caad2f6c/examples/ivf-to-mp4/main.go)는 IVF에서 AV1 영상 트랙을 가진 fragmented MP4를 만든다. 일반 MP4 변환, 원본 AAC 샘플 복사, 가변 프레임 타임스탬프, 회전, 챕터, 색 정보 보존은 별도 검증 대상이다. 첫 검증은 H.264 + AAC 입력에서 AV1 + 동일 AAC 출력으로 진행한다. Windows 기본 플레이어와 독립 디코더에서 재생 및 동기화를 확인하고 기존 품질 기준과 대조한다.

Go 도구 다운로드가 HTTP 403으로 차단되어 빌드와 실행 검증은 하지 못했다. 이번 검토는 소스와 라이선스 확인 범위이며 스토어 승인 또는 무특허 보증이 아니다.
