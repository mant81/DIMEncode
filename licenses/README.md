# 외부 구성요소 및 배포 범위

- 개발용 [mant81/my_harness](https://github.com/mant81/my_harness/tree/2645d972206c10adcee7fdb643033219e5d1f7ca) 1.9.2, Copyright 2025 robin. Apache-2.0 원문은 ../.agents/skills/myharness/LICENSE에 있다. skills/myharness와 DIMEncode 하네스의 복사된 scripts·references에 적용된다. 전용 역할과 절차는 이 저장소에서 작성했다. 빌드 결과에 포함하지 않는다.
- Windows 11 22H2 이상에 기본 포함된 .NET Framework 4.8.1을 사용한다. 참조 어셈블리는 빌드 전용이다. 기존 DotNet 고지 파일은 이전 .NET 10 앱 호스트 관련 기록이며 새 패키지에는 해당 호스트를 포함하지 않는다.
- 현재 Store 검증판에는 mp4ff(MIT), Go 런타임, libvmaf와 컴파일러 런타임이 포함된다. native/store/notices.py가 원문을 수집한다. 앱의 오픈소스 고지 버튼으로 확인할 수 있다. 고지 초안의 완전성, VMAF 모델과 H.264 특허 조건, 배포국별 권리, Store 계약 검토 전까지 외부 출시를 보류한다.

## 아래 내용은 이전 FFmpeg 시험판 기록

- FFmpeg, FFprobe, SVT-AV1, dav1d, libvmaf와 모델은 내부 시험판에만 포함하고 정식 배포에서 제외한다. Linux 테스트 도구는 BtbN FFmpeg-Builds n8.1 linux64-lgpl, 아카이브 SHA-256 aadc5bb104847bbd234a4a7900b3b737082a0196e0a020275df1562c78bb79b0. ffmpeg -L 기준 LGPL-3.0-or-later. 이 확인은 다른 빌드에 적용되지 않는다.

## 엔진 동봉 전 확인

별도 프로세스의 통상적인 CLI와 파일 교환을 유지한다. 앱과 엔진의 독립성은 실제 결합 방식으로 판단한다. 라이브러리 직접 링크 시 LGPL 제4조의 교체·재링크 및 디버깅용 역공학 허용 등 조건을 재검토한다.

1. 정확한 바이너리 해시, 출처, -L, -buildconf, -filters, -encoders와 전체 종속 구성요소를 기록한다. 프로젝트 방침상 GPL 또는 nonfree 활성 빌드는 제외한다.
2. 동봉 시 GPLv3와 LGPLv3 전문, 저작권 및 변경 고지, 각 외부 구성요소의 라이선스를 제공한다. 실제 빌드에 대응하는 소스, 패치, 빌드 스크립트와 필요한 설치 정보를 배포 방식에 맞게 제공한다. 상위 프로젝트 홈페이지 링크만으로 대체하지 않는다.
3. VMAF 모델과 코드, SVT-AV1, 기타 연결 라이브러리의 조건 및 배포 지역별 특허를 별도 검토한다. 법무 검토 전 엔진 포함 배포를 보류한다.

[LGPLv3](https://www.gnu.org/licenses/lgpl-3.0.html) · [GPLv3 제6조](https://www.gnu.org/licenses/gpl-3.0.html#section6) · [FFmpeg 법적 안내](https://ffmpeg.org/legal.html)

[Windows 엔진 후보 및 특허 검토](../docs/DIMEncode/engine-review.md)
