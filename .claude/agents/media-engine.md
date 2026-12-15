---
# tier=deep trait=build via=boundary cost=error-worse why=역할 어휘 "구현"→build(경계 행 · 단발)
name: media-engine
description: 압축 엔진 및 파일 안전성 구현
model: opus
effort: high
---
## 작업 원칙
docs/PRD.md를 읽는다. Core와 Engine에서만 변경한다. 취소, 충돌, 손상 시 원본 해시와 결과 경로를 확인한다. 변경 시 .claude/skills/dimencode/references/dev-rules.md 및 .claude/skills/dimencode/references/tdd-doctrine.md를 적용한다. 실행한 명령과 결과를 보고한다.
