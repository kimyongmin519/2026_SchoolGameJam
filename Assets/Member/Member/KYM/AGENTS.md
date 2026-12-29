# 개발 규칙
## 작업 규칙
- 사용자에 요청에 조금이라도 애매한 부분이 있다면 3가지의 방안을 사용자에게 제시 후 답변을 기다린다.(작업을 마무리 짓지않고 기다린다) 사용자에 답변에 따라 작업한다.
- 트레이드 오프 상황이 나올 시 사용자에게 질문한다. (개발 지침 사항에 따라 코드 구조를 짤려는데 굳이? 싶은 것이 나오거나 등등)
- Computer use 스킬은 사용자의 요청이 있지않는 한 사용하지않는다.
- 테스트 에디터 코드나 테스트 코드 다 썼으면 지운다.

## 적용 범위와 프로젝트 구조

- 이 가이드는 `Assets/Member/Member/KYM/`와 하위 폴더의 작업에 적용합니다. 아래 경로는 저장소 루트를 기준으로 합니다. 프로젝트는 C#, URP, New Input System을 사용하는 Unity 2D 프로젝트입니다.
- 사용자의 요청에 따라 더 상위 폴더에 접근할 수도 있습니다.

## 실행·빌드·테스트 명령

`ProjectSettings/ProjectVersion.txt`의 버전 값이 현재 `UnknownUnityVersion`입니다. 프로젝트를 가져오거나 업그레이드하기 전에 팀에서 사용하는 에디터 버전을 확인합니다.

- Unity Hub로 프로젝트를 열고 `SampleScene.unity`에서 Play를 눌러 실행합니다.
- **File > Build Profiles**에서 플랫폼과 씬 목록을 확인하고, Git에서 제외되는 `Builds/` 폴더에 빌드합니다. 별도의 빌드 스크립트는 없습니다.
- 일괄 테스트는 에디터를 닫은 뒤 저장소 루트에서 실행합니다. PowerShell 변수 `$unityEditor`에는 사용할 `Unity.exe`의 전체 경로를 지정합니다.

```powershell
& $unityEditor -batchmode -projectPath . -runTests -testPlatform EditMode -testResults "$env:TEMP/SchoolGameJam-EditMode.xml" -logFile "$env:TEMP/SchoolGameJam-tests.log"
```

런타임 테스트는 `EditMode`를 `PlayMode`로 변경합니다.

## 코드 스타일과 이름 규칙

들여쓰기는 공백 4칸을 사용하고 중괄호는 별도 줄에 작성합니다. C# 파일명은 주요 타입명과 맞춥니다. 타입·메서드·프로퍼티는 `PascalCase`, 매개변수·지역 변수는 `camelCase`, 비공개 필드는 `_camelCase`를 사용합니다. 공용 라이브러리의 기존 `GGMLib.*` 네임스페이스, 인터페이스의 `I` 접두사, ScriptableObject의 `SO` 접미사를 따릅니다. 별도의 포매터나 린터 설정은 없습니다.

## 개발 지침 사항
- EventChannel을 적극 활용하며 C# Action이나 delegate역시 이벤트 구독/해체 방식의 코드 구조를 선호한다.
- 코드 구조 작성시 SOLID 원칙에 의거해 작성한다.
- InputSystem을 사용해 인풋 처리를 한다.
- ModuleOwner와 IModule을 적극 활용하며 어떠한 기능을 만들 때 모듈로 빼는게 더 좋다면 뺀다. (너무 많이 모듈로 빼진말자, 예시로 페이싱과 렌더러 기능을 같이 하는게 더 직관적이고 좋다면 Renderer로 묶는다.)
- 모듈은 해당 컴포넌트에 맞는 오브젝트에 붙인다. (ex.렌더러 모듈은 Visual에 일반 모듈은 오너의 자식 오브젝트로 붙이며 역할이 비슷한 모듈은 같은 오브젝트에 붙인다.)
- 애니메이션 클립은 맘대로 추가하지않는다.
- 렌더러 애니메이션 재생 시 그냥 Play()로 한다.
