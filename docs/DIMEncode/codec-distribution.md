# Microsoft Store 코덱 선정 재검토

현재 배포 승인된 영상 코덱은 없다. 등록과 외부 전달은 보류한다. 기존 ZIP은 검증 이력으로 유지한다. 특허 침해 여부가 확정됐다는 의미는 아니다.

| 후보 | 검토 결과 |
|---|---|
| SVT-AV1, rav1e, dav1d | [AOM Patent License 1.0](https://code.videolan.org/videolan/dav1d/-/blob/1.5.2/doc/PATENTS) 1.1, 1.2, 2.9, 2.10의 허여자 및 대상 청구항 범위를 넘어서는 권리는 확인되지 않았다. |
| libvpx VP8/VP9 | [Google PATENTS](https://github.com/webmproject/libvpx/blob/main/PATENTS)는 Google이 허여 가능한 해당 구현의 청구항으로 한정한다. |
| OpenH264 | [Cisco FAQ](https://github.com/cisco/openh264/blob/gh-pages/faq.html)와 [바이너리 조건](https://github.com/cisco/openh264/blob/gh-pages/BINARY_LICENSE.txt)상 직접 빌드·동봉 시 Cisco의 비용 부담을 전제할 수 없다. 별도 다운로드는 오프라인 요구와 충돌한다. |
| Windows H.264 | [Microsoft 인코더 문서](https://github.com/MicrosoftDocs/win32/blob/docs/desktop-src/medfound/h-264-video-encoder.md)에서 기능은 확인했다. 앱 배포자의 모든 용도에 적용되는 특허 허여를 확인하지 못했다. |

MP4 재인코딩 없이 최상위 free 박스만 제거하는 방법도 살펴봤다. 891,298바이트와 77,194바이트 샘플에서 각각 8바이트였다. 미디어 오프셋도 수정해야 하며 두 파일 모두 최소 절감률 5%에 미달한다. 제품 요구를 대체하지 않는다.

배포 판단을 위해 출시 국가, 유료 여부와 배포 주체, 기업용 범위를 정하고 해당 제품의 특허 허여 또는 비적용 근거를 확인해야 한다. 현행 제3자 특허 풀의 적용 대상과 요율은 미확인이다.
