# Windows 배포 검토 결과

**상업용 엔진 동봉 보류.** 기존 앱 단독 패키지 검사를 유지한다. 특정 국가에서의 무침해 의견이나 특허 실시권 확보를 의미하지 않는다. Windows x64 오프라인 유료 설치 프로그램에 FFmpeg와 FFprobe를 별도 프로세스로 포함하는 경우를 검토했다.

## 후보와 증거

| 후보 | 확인 결과 | 판단 |
|---|---|---|
| [BtbN](https://github.com/BtbN/FFmpeg-Builds/releases) n8.1 win64-lgpl | ZIP SHA-256 fcdb0dad74b256fd7c9403ec56c8b8bd4b90a16a337bdd7c3d366ff7289573ce. [두 EXE의 해시 및 내장 구성 문자열](windows-build.txt) 확인 | 테스트 전용 |
| 같은 버전 win64-lgpl-shared | ZIP SHA-256 3040122db285341a17e7ba0c66faa62a7b51ea72a3b3b10cfdb02370eff7fa08. avcodec-62.dll 내장 구성 확인 | 테스트 전용 |
| [FFmpeg 공식 저장소 n8.1.4](https://github.com/FFmpeg/FFmpeg/tree/n8.1.4) | [태그 소스](https://codeload.github.com/FFmpeg/FFmpeg/tar.gz/refs/tags/n8.1.4) 관측 SHA-256 accaca88bdcfa2ee534ab8fbd49c8d6ec204067f203e4113e02dc9c8cb8446b0. LICENSE.md가 공식 원문과 일치. 서명 검증 및 Windows 빌드 미실시 | 최소 구성 자체 빌드의 출발점 |

BtbN 두 ZIP은 게시된 체크섬과 일치했다. 내장 설정에 --enable-version3, libsvtav1, libvmaf, libopenh264가 있고 --enable-gpl, --enable-nonfree는 발견되지 않았다. 각 ZIP에 LGPLv3 전문은 있으나 그 안에서 GPLv3 전문, 모든 구성요소별 고지와 대응 소스 일체를 확인하지 못했다. 별도 제공 가능성은 남아 있다. latest는 바뀌므로 파일명만으로 재승인하지 않는다. Windows 실행 검증은 하지 않았다. 공식 태그 소스는 이 두 ZIP의 대응 소스임이 입증되지 않았다.

## 저작권과 배포 조건

1. FFmpeg를 직접 링크하지 않고 독립 실행 파일과 표준 CLI·파일로 통신하는 현재 구조를 유지한다. 독립 저작물의 단순 집합이라면 앱 소스 공개가 일반적으로 요구되지 않는다. 실제 결합과 설치 약관을 검토한다. 엔진에 대한 재배포·수정 권리를 앱 약관에서 제한하지 않는다.
2. [FFmpeg 라이선스](https://github.com/FFmpeg/FFmpeg/blob/n8.1.4/LICENSE.md) 문서에는 VMAF 관련 Apache 2.0 설명이 남아 있고 [검사한 VMAF 원문](https://github.com/Netflix/vmaf/blob/cf677ba/LICENSE)은 BSD-2-Clause-Patent다. 버전별 근거를 보존하고 LGPLv3 이상을 기준으로 검토한다. VMAF 고지·면책문을 포함하고 내장 모델과 학습 데이터에서 유래한 별도 조건을 확인한다.
3. [SVT-AV1 해당 리비전](https://github.com/AOMediaCodec/SVT-AV1/tree/5fdf6b2f373bd96256bb6b45f892077b1b4431d9)은 BSD-3-Clause-Clear다. 저작권·조건·면책문을 동봉하고 보증·추천으로 오인될 명칭 사용을 피한다. 두 EXE에서 5fdf6b2f3 및 cf677ba 문자열을 확인했다. 이는 전체 의존성 출처 증명으로 충분하지 않다.
4. 자체 빌드는 --disable-autodetect --disable-gpl --disable-nonfree --enable-version3 --disable-network를 출발점으로 삼고 --disable-everything 이후 필요한 MP4, 검증 필터, 승인된 디코더, libsvtav1과 libvmaf 등을 명시적으로 허용한다. 실제 활성화 목록, 전이 의존성, 도구 체인 런타임, 모델과 바이너리 해시까지 기록한다. 설정 제안이며 완성된 빌드 명령은 아니다.
5. [LGPLv3](https://www.gnu.org/licenses/lgpl-3.0.html)와 [GPLv3 §6](https://www.gnu.org/licenses/gpl-3.0.html#section6) 전문, 제3자 고지, 변경 내역과 날짜를 보존한다. 정확히 일치하는 대응 소스, 패치, 구성·컴파일·설치 스크립트를 바이너리와 같은 매체에 담거나 다운로드 위치에서 추가 비용 없이 동등하게 제공한다. 제품 양도 시 설치 정보 의무 적용 여부도 확인한다. 재빌드와 오프라인 설치를 시험한다. [검토용 원문](../../licenses/review/)은 전체 배포 고지 묶음으로 사용할 수 없다.

## 코덱 특허 검토

| 경로 | 적용 검토 |
|---|---|
| AV1 출력 및 입력 | [AOMedia Patent License 1.0](../../licenses/review/SVT-AV1-PATENTS.md)은 허여자의 필수 청구항에 한정된다. 바이너리 자료에 전문 수록, 자체 필수 청구항 제공 조건과 방어적 종료 조항 검토가 필요하다. [Sisvel](https://www.sisvel.com/) 등 제3자 권리는 별개다. |
| AVC/H.264 및 HEVC/H.265 입력 | 영상 인코딩은 AV1이어도 원본을 디코딩한다. [Via LA](https://www.via-la.com/)와 [Access Advance](https://accessadvance.com/) 등 관련 프로그램의 현행 관리 주체와 소프트웨어 디코더 적용 범위를 확인한다. OpenH264가 포함돼도 Cisco 제공 바이너리의 특허료 부담 조건이 이 빌드에 승계된다고 가정하지 않는다. |
| AAC 등 오디오 | 출력은 스트림 복사하지만 Validation.Inspect에서 원본과 결과의 모든 오디오를 디코딩한다. AAC 디코더 및 다른 허용 오디오 형식의 권리 확인이 필요하다. |
| 기타 코덱 | 현재 입력 코덱 허용 목록이 없다. 미사용 인코더와 디코더도 배포 대상에 포함될 수 있다. 자체 빌드부터 제거하고 앱에서도 입력을 제한한다. |

특허풀 공식 사이트 접근 제한으로 현재 요율, 대상 제품 정의, 국가별 유효 청구항과 면제 여부는 확인하지 못했다. 출시 국가, 법인과 계열사, 예상 배포 수량, 유료·무료 및 기업용 공급 방식, 기존 계약을 확정하고 국가별 특허 전문가에게 유효 청구항 대조와 계약 범위 확인을 의뢰한다. 풀의 존재만으로 지급 의무를 단정할 수 없다.

**출시 조건**은 실제 빌드의 구성요소별 권리·대응 소스 검증, 사용 지역별 특허 검토 및 필요한 계약, 배포 약관과 고지 검수, 설치 파일 재검사다. 미확인 항목이 남으면 엔진 동봉을 보류한다.

## MIT 전환 후 동봉 여부 재검토

- 로컬 빌드와 제3자 전달을 구분한다. 빌드 서버에서 내부 시험만 하는 경우와 달리 설치 프로그램, ZIP 또는 별도 다운로드로 고객에게 EXE를 전달하면 해당 재배포 조건이 적용된다.
- [Tools.cs](../../src/DIMEncode.Engine/Tools.cs)는 별도 프로세스와 표준 CLI를 사용한다. 현재와 같은 독립 프로그램의 단순 집합으로 인정되는 경우 [GPLv3 §5](../../licenses/review/FFmpeg-COPYING.GPLv3)에 따라 앱의 MIT 조건을 유지할 수 있다. 한 설치 프로그램에 함께 담는 것은 가능하다. FFmpeg 자체에 MIT를 적용할 수는 없다.
- [공식 체크리스트 원문](https://github.com/FFmpeg/web/blob/master/src/legal)의 DLL 권고는 라이브러리 링크의 준수 예시다. 독립 실행 파일을 동봉할 때 DLL 방식이나 사용자의 별도 설치가 필수라는 의미는 아니다. 앱에 직접 링크하도록 변경하면 [LGPLv3 §4](../../licenses/review/FFmpeg-COPYING.LGPLv3)를 다시 검토한다.
- 다운로드 배포 시 GPLv3 §6(d)에 따라 구매자에게 추가 비용 없이 바이너리 옆에 정확한 대응 소스 다운로드를 명확히 안내할 수 있다. 제3자 서버도 동등한 접근 및 지속적인 가용성을 보장하면 가능하다. 고객이 반드시 소스를 내려받을 필요는 없다. BtbN의 변경되는 latest 링크나 다른 공식 태그만으로는 대응성을 보장할 수 없다.
- 원본 publish는 검사 통과. 임시 복사본에 기존 해시와 일치하는 Windows EXE 두 개를 넣자 scripts/check-release.py가 두 파일을 모두 미검토 대상으로 거부했다. 이 검사는 프로젝트 파일 목록을 확인하며 법적 적합성을 판단하지 않는다. 배포 구성은 변경하지 않았다.

## 자체 빌드 내부 검증판

[빌드 절차](../../scripts/windows-engine/README.md)와 [소스 해시](../../scripts/windows-engine/sources.lock)를 추가했다. 위 BtbN 후보와 구분한다. FFmpeg n8.1.4, SVT-AV1 5fdf6b2f3, dav1d 1.5.2, VMAF cf677ba를 MinGW-w64로 크로스 컴파일했다. 구성 결과 LGPL 3 이상이며 GPL, nonfree, 네트워크를 비활성화했다. Windows EXE 두 개를 독립 프로세스로 실행한다.

- ffmpeg.exe SHA-256 eca9df64e1d5b400a7d9c0790c97877b9c6996f624fe39f0117ae7ad4121e4fe
- ffprobe.exe SHA-256 bbbc66afb0797bed5226a775b07655a61c67fbe5bce46ecc2c50547dabe688b4
- 앱은 영상 H.264, MPEG-4 Part 2, AV1과 오디오 AAC만 수용한다. MPEG-4 Part 2가 H.263 디코더를, MOV 출력이 AC-3 파서 등을 추가한다. 관련 특허 검토에 포함해야 한다.
- 내부 패키지에 엔진 소스 4개, 구성 헤더, 빌드 스크립트와 주요 고지를 넣었다. VMAF 내장 모델 전체와 전이 의존성의 권리, 대응 소스 완전성, 국가별 특허 및 계약 검토가 남았다. 기존 앱 전용 배포 정책은 유지한다.

## 4.8.1 동봉판 재검토

동봉 자체가 금지된다는 근거는 발견하지 못했다. DIMEncode에만 MIT를 적용한다. FFmpeg 실행 파일은 독립 프로그램으로 취급하고 LGPLv3 이상 조건을 유지한다. GPLv3 전문은 LGPLv3가 해당 조건을 포함하기 때문에 제공한다. 외부 배포 완전 준수 판정은 유보한다.

시험 ZIP SHA-256은 fe8c2280aac8bf3b171a471fcd6f52110dbf1d31b36f2038210956d75a32892a이다. 기존 검토 대상과 같은 엔진 두 개를 사용했다. 새 THIRD-PARTY-NOTICES.txt에서 구성별 원문 경로를 안내하고 dav1d/doc/PATENTS를 별도로 복사했다. 원본 소스 아카이브의 일반 파일 12,875개를 빌드 폴더와 비교해 내용 차이가 없음을 확인했다. 신규 생성 파일 및 모든 전이 의존성의 권리까지 보증하는 검사는 아니다.

- FFmpeg, SVT-AV1 및 하위 fastfeat·safestringlib, dav1d, VMAF 및 libsvm의 주요 고지를 원본과 대조했다. MinGW 및 GCC 패키지 고지는 존재를 확인했다. 컴파일러 런타임 예외 적용과 개별 파일 고지의 완전성은 추가 검토 대상이다.
- FFmpeg에 내장된 VMAF 모델 JSON 25개를 확인했다. 실제 사용 모델 하나에 한정해 권리를 판단해서는 안 된다. 전 모델 배포 권리 확인 또는 최소 모델만 넣은 재빌드가 필요하다.
- AOMedia, Via LA, Sisvel, Access Advance 공개 사이트 요청은 HTTP 403으로 차단됐다. 첨부된 AOMedia 특허 조건 외 현재 요율·국가별 특허 실시 허락은 확정하지 않았다. 외부에 제공하기 전 판매 지역과 계약을 기준으로 검토한다.

### 대체 후보 검토 범위

| 후보 | 확인 사항 |
|---|---|
| [MediaInfoLib](https://github.com/MediaArea/MediaInfoLib/blob/master/License.html) 및 [ZenLib](https://github.com/MediaArea/ZenLib/blob/master/License.txt) | 각각 BSD 2조항과 zlib 계열. 분석 용도이며 선택 기능의 의존성 별도 확인 필요 |
| [L-SMASH v2.14.5](https://github.com/l-smash/l-smash/tree/v2.14.5) | ISC 계열 허가문. 이 태그에서 av01 및 av1C 처리 근거를 확인하지 못해 AV1 MP4 경로 채택 보류 |
| [OpenH264](https://github.com/cisco/openh264/blob/master/LICENSE) | BSD 2조항. 별도 Cisco 바이너리의 특허 조건을 자체 배포에 그대로 적용할 수 있다고 가정하지 않는다 |
| [libaom 미러](https://github.com/mozilla/aom/blob/master/LICENSE) | 미러의 BSD 계열 원문만 확인. 최신 공식 버전 및 특허 조건 승인 근거로 사용하지 않는다 |
| Windows Media Foundation | OS API 사용 후보. Windows 구성요소 자체를 동봉하지 않으며 코덱별 지원 여부는 실기기 검증 필요 |

위 대체 후보는 현재 패키지에 추가하지 않았다.
