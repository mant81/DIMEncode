# DIMEncode 개발
저장소 안의 .agents/skills/dimencode/SKILL.md 절차와 docs/PRD.md를 따른다. 하네스 자체를 갱신할 때는 .agents/skills/myharness/SKILL.md를 사용한다.
기존 체크아웃에서 작업한다. 요청 없이 별도 worktree를 만들지 않는다. 원본과 기존 결과를 보존하고 검증 실패를 완료로 처리하지 않는다.
## 하네스: dimencode
<!-- harness-profile:premise sha256=306e3abc3d1a552844f59b90fe7d398f65be0d79085957154a41b5a64f545c59 -->
**전제:** 프로파일 `.claude/skills/dimencode/harness-profile.json` (2026-12-15 · 팩토리 unknown)
- ⚠ 가정(무응답): 완료 기준 = 테스트 게이트 통과 · 산출물 경로 존재
- ⚠ 가정(무응답): 비가역 = 모름 — 비가역으로 취급
- ⚠ 가정(무응답): 실패 비용 = 오류가 더 아프다 — 늦더라도 정확하게
- ⚠ 가정(무응답): 승인 지점 = 「모름 — 비가역으로 취급」 직전 승인 · 중대 단계 승인 사다리(PRD→계획서→실행)
- ⚠ 가정(무응답): 기존 자산 = 재사용 우선 — 에이전트 0·스킬 0
- ⚠ 가정(무응답): 외부 반출 = 허용 목록만 — 현재 런타임 + 이미 설치해 쓰는 리뷰어 엔진
- 비가역: 모름 — 비가역으로 취급 → 이 목록에 닿는 단계는 중대
<!-- /harness-profile:premise -->
