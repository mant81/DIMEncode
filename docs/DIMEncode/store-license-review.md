# DIMEncode Store 내부 검증판 라이선스 검토

검토 대상은 DIMEncode-store-internal.zip이며 SHA-256은 `dc61d9196ed666e4dca4ca1803afcfe5e6f5b9a8cd26ab57b796da2c6d69658b`이다. 외부 출시는 보류를 권한다.

## 확인된 고지 누락

ZIP의 codec.exe와 로컬 libSvtAv1Enc.a를 MinGW nm으로 대조했다. 전역 코드 심볼이 일치하는 오브젝트 이름 269개 중 266개에 대응하는 Source/Lib 소스를 고정 해시 아카이브와 대조했다. 나머지 3개는 third_party/fastfeat 파일명과 일치하며 해당 LICENSE는 동봉돼 있다. 이 방법으로 모든 인라인 코드, 헤더 및 정적 라이브러리의 출처가 입증되지는 않는다.

| 원본 | 확인 근거 | 동봉 문서에서 누락된 표기 |
|---|---|---|
| Source/Lib/Globals/enc_handle.c | svt_av1_enc_init_handle | Copyright(c) 2019 Intel Corporation |
| Source/Lib/Codec/rc_crf_cqp.c | svt_av1_rc_calc_qindex_crf_cqp | Copyright(c) 2026 Meta Platforms, Inc. and affiliates. |
| Source/Lib/Codec/motion_estimation.c | 오브젝트 심볼 대조 | Copyright(c) 2019 Netflix, Inc. |

[SVT-AV1 원본](https://github.com/AOMediaCodec/SVT-AV1/tree/5fdf6b2f373bd96256bb6b45f892077b1b4431d9)의 LICENSE.md와 LICENSE-BSD2.md 모두 제2항에서 바이너리 배포 문서에 저작권 표시, 조건 및 면책문 재현을 요구한다. 기존 ZIP에는 두 원문이 있으나 위 개별 표기는 없다. svt-notices-draft.txt는 보완용 초안이다. 별도 표기가 없는 enc_mode_config.c, 헤더와 어셈블리 매크로의 적용 조건도 확인하고 native/store/notices.py와 패키지 검사에 반영한 뒤 새 ZIP을 검증해야 한다.

## 기타 범위

- SHA256SUMS 26개 통과. 자체 MIT 원문, mp4ff MIT 원문, SVT-AV1·dav1d·VMAF 주 고지와 두 AOM 특허 문서를 원본과 대조했다. Go 1.24.4, MinGW 및 GCC 런타임 예외 문서가 있다. 컴파일러 예외의 전체 적용 조건을 독립 입증한 것은 아니다.
- FFmpeg 실행 파일 및 대표 libavcodec, libavformat 함수가 발견되지 않았고 현재 빌드 명령에도 해당 링크가 없다. 이전 ZIP의 FFmpeg 배포 조건 및 dav1d 소스 루트 이슈는 이 바이너리 전용 ZIP에 적용할 사안으로 보지 않는다.
- 기존 VMAF 추가 고지와 dav1d 추가 고지가 있다. codec.exe에서 JSON 모델 25개 일치를 확인했다. VMAF BSD-2-Clause-Patent의 허여는 기여자가 허여 가능한 필수 청구항에 한정된다.
- AOM Patent License 1.0은 허여자의 필수 청구항에 한하여 무상이며 상호 제공 및 방어적 종료 조항이 있다. H.264는 OS에서 디코딩하며 AAC는 복사한다. 국가별 특허, 최신 스토어 계약, 실제 배포 형태와 법적 적합성은 미확정이다.

## 추가 고지 적용 후 확인

DIMEncode-store-notices.zip SHA-256 `3f720ef7778f4888ee3c813be9bd350d12330c0a902a511c327be91042759e3d`. 기존 ZIP의 검증된 바이너리를 그대로 사용했다. 27개 체크섬과 ZIP 무결성을 검사했다. 변경 파일은 licenses/NOTICE.txt, licenses/svt-additional.txt, SHA256SUMS뿐이다. native/store/notices.py는 SVT 추가 고지와 두 x86 어셈블리 매크로의 ISC 원문, vector.h의 MIT 원문을 포함한다. vector.h 고지는 보수적으로 추가했으며 해당 코드의 실제 링크를 확인했다는 뜻은 아니다.

동봉된 dav1d-doc-PATENTS의 AOM Patent License 1.0 제1.1, 1.2.1(b), 1.3, 2.9~2.10을 대조했다. 바이너리 배포용 원문을 제공했다. 허여자의 현재 및 장래 소유·통제 대상 중 정의에 해당하는 청구항에 무상 허여가 적용된다. 배포자가 보유·통제하는 해당 청구항도 동일한 조건으로 제공해야 한다. 특정 특허 소송 참여 시 예외를 제외하고 허여가 종료될 수 있다. 외부 권리자의 특허까지 보장되지 않는다. AOM, Sisvel, Access Advance, Microsoft Learn 직접 조회는 HTTP 403으로 차단돼 최신 요율과 스토어 계약을 검증하지 못했다. 출시국과 배포 주체의 보유 특허를 확인하기 전에는 외부 출시 승인을 권하지 않는다.
