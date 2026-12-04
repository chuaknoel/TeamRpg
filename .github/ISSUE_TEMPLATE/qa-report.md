---
name: QA 재현 보고
about: 특정 빌드에서 발생한 동작과 기대 결과를 비교합니다.
title: ''
labels: ''
assignees: ''
---

## 대상

- 작업 ID · 브랜치 · 빌드 · 제품 SHA
- 실행 환경 · SDK · 터미널과 오디오 구성
- 관련 시스템 · 승인 스펙 · 담당 개발자

## 재현

1. 시작 상태, 직업, 인벤토리, 저장 데이터나 RNG 조건을 기록합니다.
2. 입력 순서와 관측 위치를 기록합니다.
3. 실제 결과와 기대 결과, 재현 횟수/실행 횟수를 기록합니다.

## 판정과 후속 작업

- 분류 · Bug / By Design / Specification Check / Improvement / Technical Debt
- 심각도 · Critical / High / Medium / Low
- 우선순위와 근거 · 수정 위험도
- 증거 · 개인정보를 제거한 로그, 관련 출력과 상태 변화
- 수정 담당·커밋·결과
- 재검증 담당·기준 SHA·입력·결과
