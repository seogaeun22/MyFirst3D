# 카드 발표 구성 미니게임

## 빠른 실행

Unity 메뉴에서 `Tools > MyFirst3D > Card Presentation Mini Game > Open Demo and Play`를
선택하면 데모 씬으로 이동하고 바로 실행됩니다.
프리팹과 데모 씬을 다시 생성해야 할 때만 같은 메뉴의 `Rebuild Assets`를 사용합니다.

## 스토리 연결

1. 미니게임 노드의 `Mini Game Prefab`에
   `Assets/CardPresentationMiniGame/Prefabs/CardPresentationMiniGame.prefab`을 지정합니다.
2. 성공 분기의 결과 키를 `success`, 시간 종료 분기의 결과 키를 `failure`로 지정합니다.

프리팹의 `CardPresentationMiniGame` 컴포넌트에서 제한시간, 슬라이드 시간,
결과 키를 변경할 수 있습니다. 스토리에서 사용할 때 `Begin On Start`는 끈 상태로 둡니다.

모든 카드는 `Resources/PixelCards`의 도트 일러스트를 사용합니다.
세 번째 카드는 각 장면의 두 도트 프레임을 2.4초 주기로 교차 재생합니다.
게임 시작 전에는 흰색 가로 배너가 슬라이드되어 들어오고, 설명과
`Tip. 지금까지의 대화를 떠올려보세요!`가 표시됩니다. 3초 뒤 배너가 반대편으로
슬라이드되어 사라진 다음 30초 타이머가 시작됩니다.

## 디자인 토큰

- Background Gradient: `#FFB8C4` → `#FFD1D9` → `#FFE6E8`
- Surface: `#FFF9F0`
- Soft Pink: `#FFC7D0`
- Main Pink: `#FC6D77`
- Accent Pink: `#D94358`
- Deep Pink: `#A92A3E`
- Logo Ivory: `#FDF7E5`
- Logo Outline: `#671C19`
- Ink: `#55252A`
- Muted: `#76515A`
- Border: `#87302D`
- Disabled: `#D9A9B0`
- Success: `#477454`
- Failure: `#A92A3E`
