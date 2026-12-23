# Windows 4.8.1 패키지 재검토

> 이전 FFmpeg ZIP의 검토 기록이다. 새 검증판은 [Store 전환 결과](results.md)를 참조한다.

검토한 DIMEncode.zip SHA-256은 `fe8c2280aac8bf3b171a471fcd6f52110dbf1d31b36f2038210956d75a32892a`이다. 외부 배포는 보류를 권한다.

- SHA256SUMS와 scripts/windows-engine/notices.py 검증 통과. 이 검사는 모든 하위 파일의 고지 의무를 검사하지 않는다.
- 자체 앱은 MIT이며 별도 프로세스와 표준 입출력으로 통신한다. FFmpeg는 LGPLv3 이상이며 GPL 및 nonfree 옵션은 꺼져 있다. 라이선스와 소스 및 빌드 스크립트가 있다. 깨끗한 환경에서 전체 재빌드는 이번에 검증하지 않았다.
- ZIP의 ffmpeg.exe와 로컬 빌드의 해시가 같다. 로컬 ffmpeg_g.exe의 _iqa_ssim, vmaf_fex_ciede, vmaf_fex_psnr_hvs 심볼과 ZIP 실행 파일의 문자열을 대조했다. libvmaf/src/feature 아래 iqa/ssim_tools.c, ciede.c, third_party/xiph/psnr_hvs.c의 Tom Distler, Joshua Holmer, Xiph.Org 고지가 독립 고지 파일에 없다. 소스 압축 파일에는 원문이 있다. vmaf-notices-draft.txt는 관련 원문을 모은 부분 초안이다.
- 배포 전 위 고지를 패키지에 반영하고 dav1d 등 다른 구성요소의 파일별 고지, 내장 VMAF 모델 25개의 적용 조건과 재빌드 가능성을 확인한다. AV1 특허 허여 범위와 H.264/AAC 디코더의 국가별 특허 조건도 별도 검토한다.

[FFmpeg 배포 안내](https://ffmpeg.org/legal.html) · [LGPLv3](https://www.gnu.org/licenses/lgpl-3.0.html) · [GPLv3 제5·6조](https://www.gnu.org/licenses/gpl-3.0.html)

## 추가 원문 조사

- [Netflix VMAF LICENSE](https://github.com/Netflix/vmaf/blob/cf677ba/LICENSE) 제2항은 바이너리 배포 자료에 저작권, 조건, 면책을 요구한다. [빌드 설정](https://github.com/Netflix/vmaf/blob/cf677ba/libvmaf/src/meson.build)이 model/에서 가져온 JSON 25개를 원본과 대조하고 ZIP 실행 파일에서도 같은 바이트열을 확인했다. model/에 별도 라이선스 파일은 발견되지 않았다. 프로젝트 BSD-2-Clause-Patent 적용이 합리적이며 모델별 별도 허가가 필수라는 근거는 찾지 못했다. 특허 허여는 기여자가 허여할 수 있는 필수 청구항 범위다.
- [dav1d 특허 원문](https://code.videolan.org/videolan/dav1d/-/blob/1.5.2/doc/PATENTS) 1.1~1.3은 허여자의 필수 청구항 무상 이용, 배포자의 필수 청구항 동일 조건 제공, 고지 재현 및 특정 특허 소송 시 종료를 규정한다. 1.2.1(a)는 소스 루트에 원문을 요구한다. ZIP의 dav1d.tar.gz 내부에는 dav1d-1.5.2/doc/PATENTS만 있다. 원본 아카이브를 보존하면서 배포용 소스 트리 루트에도 PATENTS를 추가하는 방안을 권한다. 바이너리용 원문은 licenses/에 있다. dav1d-notices-draft.txt는 src 및 include의 265개 파일에서 66개 고지 묶음을 추출했다. 미사용 아키텍처도 포함한다.
- [SVT-AV1](https://github.com/AOMediaCodec/SVT-AV1/tree/5fdf6b2f373bd96256bb6b45f892077b1b4431d9)은 README 기준 BSD-3-Clause-Clear와 AOM Patent License 1.0을 적용한다. Source/API/EbSvtAv1.h 등은 Intel 저작권과 BSD-2-Clause를 명시한다. 두 BSD 원문을 유지하고 파일별 권리자를 추가 대조한다.
- ZIP의 sources/config_components.h에서 H263, H264, MPEG4, AAC, LIBDAV1D 디코더를 확인했다. H264/AAC 인코더는 꺼져 있다. 단순 오디오 복사 설정으로 동봉 디코더 배포 검토가 끝나지 않는다. Via LA, Sisvel, Access Advance 및 AOM 웹사이트 접속이 HTTP 403으로 차단되어 국가별 현행 유효 특허, 라이선스 대상과 요율은 확인하지 못했다. 위 검토는 동봉 원문에 근거한다.

## FFmpeg 파일별 조건 재검증

같은 ZIP에서 SHA256SUMS와 notices.py 검증을 다시 통과했다. ffmpeg_g.exe와 ffprobe_g.exe에서 각각 av_sscanf와 ff_j_rev_dct 심볼을 확인했다. 두 파일을 strip한 결과는 PE 시간과 체크섬 필드를 제외하면 ZIP 실행 파일과 바이트 단위로 같다.

- [avsscanf.c](https://github.com/FFmpeg/FFmpeg/blob/n8.1.4/libavutil/avsscanf.c)의 Rich Felker 등 MIT 고지는 소스 압축 파일 안에만 확인됐다. DIMEncode의 MIT 고지와 저작권자가 다르므로 독립 고지에도 원문을 싣는 것을 권한다.
- [FFmpeg LICENSE.md](https://github.com/FFmpeg/FFmpeg/blob/n8.1.4/LICENSE.md#L68-L73)와 jrevdct.c에 따라 IJG 유래 3개 파일의 수정 내용을 문서화한다. ZIP 원본과 빌드 트리에 차이가 없었다. 실행 파일만 배포할 때의 IJG 출처 표기 조항은 소스를 함께 제공한 현재 ZIP에 그대로 적용되지 않는다. 원본 README 포함 조건은 파일 헤더에 있는 고지만으로 충분한지 추가 확인이 필요하다.
- ffmpeg-notices-draft.txt는 위 원문과 x86inc.asm의 ISC 고지를 모은 초안이다. 배포물에는 반영하지 않았다. 고지 초안만으로 모든 권리가 확보되지는 않는다.

## Microsoft Store 출시 판단

[Microsoft 공식 저장소의 정책 7.19](https://github.com/MicrosoftDocs/windows-dev-docs/blob/docs/hub/apps/publish/store-policies.md) 기준이다. 시행일은 2025-10-14이고 제출 시점 최신판과 Partner Center 개발자 계약은 확인하지 못했다.

- 11.2와 10.2에 따라 제3자 사용 권한과 필수 고지를 확보한다. 앱 자체 MIT 적용 범위를 명시하고 스토어 약관과 앱 EULA가 엔진 수정 및 재배포 권리를 제한하는지 확인한다.
- MSIX를 우선 검토한다. 앱은 설치 경로의 engine에서 별도 프로세스를 실행한다. 설치 후 소스와 고지를 사용자가 복사할 수 있는지, 별도 폴더에서 엔진을 재빌드하고 실행할 수 있는지 시험한다. MSIX 설치 폴더의 직접 교체 제한만으로 LGPL 위반이라고 결론 낼 수 없다.
- 10.2.9의 외부 설치 URL 경로라면 무인 설치 가능한 독립 MSI/EXE와 모든 PE의 서명이 필요하다. ZIP의 EXE 3개와 DLL 2개에서 PE 인증서 테이블이 모두 비어 있다. 이 요건을 스토어 서명 MSIX에 그대로 적용하지 않는다.
- 10.2.4는 외부 의존성이 있으면 설명 시작 부분에 밝히도록 한다. FFmpeg를 동봉할 경우 별도 설치 의존성은 없다.
