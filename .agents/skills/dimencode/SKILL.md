---
name: dimencode
description: DIMEncode Windows MP4 압축, WPF 대기열, FFmpeg 엔진, 검증 및 회귀 테스트 변경을 조율한다.
---
# DIMEncode 개발 절차
1. docs/PRD.md에서 인수 조건과 보존 조건을 확인하고 변경 범위를 정한다. git status로 기존 변경을 점검한다.
2. 엔진과 화면의 계약을 src/DIMEncode.Core에서 먼저 확인한다. 독립적인 구현은 media-engine 및 desktop-ui에 분리하고, media-qa가 테스트와 실패 경로를 독립 검토한다. 역할 호출이 불가능하면 동일 순서로 로컬에서 진행한다.
3. 오류 재현 테스트부터 실행하고 수정 후 재실행한다. README.md의 빌드와 통합 검사를 수행한다. fixture 및 원본은 외부에 전송하지 않는다.
4. 결과와 남은 위험을 docs/DIMEncode에 기록한다. 리뷰 도구가 없으면 내부 검토 범위를 명시한다. 별도 요청 없는 배포나 원격 쓰기는 하지 않는다.

## 완료 기준
<!-- harness-profile:completion sha256=9affe04b6744e78ba98b99afd83eaf342126bda75d7ff7da1b75b9114fadb94e -->
- 테스트 게이트 통과 (`tests-pass`)
- 산출물 경로 존재 (`artifacts-present`)
<!-- /harness-profile:completion -->

## 리스크 등급
<!-- harness-profile:tier sha256=e18d1b091246ae63c968608d3146deab2739df6bffd3459b98d7323799b76e2f -->
단계 등급은 아래를 위에서부터 적용해 처음 맞는 것으로 정한다.
1. 단계 산출물이 비가역 목록에 닿는다 → 중대(critical) — 비가역: 모름 — 비가역으로 취급 (`unknown`)
2. 계약 변경·다도메인(SKILL.md 5-6 표) → 중대(critical)
3. 다파일·기능 추가 → 표준(standard)
4. 그 밖 → 경량(light)
하한: 실패 비용 = 오류 우선 → 코드·설계 단계는 최소 표준(standard)
<!-- /harness-profile:tier -->

## 승인 관문
<!-- harness-profile:approval sha256=2d080c0950f6fddd4bd29237e2b07bcc78717ec7f58a5dd86403012736b53f9f -->
- 「모름 — 비가역으로 취급」 직전 승인 (`before:unknown`)
- 중대 단계 승인 사다리(PRD→계획서→실행) (`ladder`)
- 자율 노브(_workspace/.autonomous): 허용하지 않음
<!-- /harness-profile:approval -->

## 기존 자산
<!-- harness-profile:assets sha256=3dda7bad3783846dc5161782fcc27e7b9b0469e18f03da1f750daf17ee53bc13 -->
- 정책: 재사용 우선 — 에이전트 0·스킬 0 (`reuse`)
- 스캔된 에이전트(0): 없음
- 스캔된 스킬(0): 없음
<!-- /harness-profile:assets -->
