# HdrSwitcher

Win32 디스플레이 API를 사용하여 연결된 디스플레이를 열거하고, 디스플레이별로 HDR(Advanced Color)을 켜고/끄는 간단한 Windows WPF 유틸리티입니다. .NET 9과 CsWin32 기반으로 작성되었습니다.

## 개요(Overview)
HdrSwitcher는 현재 디스플레이 토폴로지(QueryDisplayConfig)를 조회하고, 각 디스플레이 타깃의 Advanced Color(HDR) 지원 여부와 ‘실효 활성 상태’를 확인한 뒤, DisplayConfigSetDeviceInfo 호출로 상태를 변경합니다. UI는 두 개의 패널로 구성됩니다.
- 좌측: 현재 HDR 지원/상태를 표시하는 디스플레이 목록. 행을 선택(표시)하여 변경을 준비할 수 있습니다.
- 우측: 보류(pending) 변경 내역. 적용 시 실제 상태와 원하는 상태가 다른 항목만 변경됩니다.

핵심 동작/주의 사항:
- Advanced Color 지원을 보고하는 디스플레이만 표시합니다.
- “실효 활성”은 “활성 요청 && 시스템/드라이버에 의해 강제 비활성화가 아님”으로 해석합니다.
- 적용 후 실제 상태를 다시 조회하여 UI를 동기화하고, 실패한 항목은 디스플레이별 오류 코드를 16진수로 표시합니다.

## 기술 스택(Tech Stack)
- 언어: C# (nullable 사용, implicit usings)
- 애플리케이션: WPF 데스크톱 앱(Windows 전용)
- 대상 프레임워크: net9.0-windows
- 프로젝트 SDK: Microsoft.NET.Sdk
- 상호 운용(Interop):
  - Microsoft.Windows.CsWin32 (0.3.205): 강타입 Win32 P/Invoke (Windows.Win32.* 네임스페이스)
  - Vanara.PInvoke.Gdi32 (4.2.1), Vanara.PInvoke.User32 (4.2.1): 보조 P/Invoke 라이브러리
- 패키지 관리자: NuGet (csproj의 PackageReference)

## 요구 사항(Requirements)
- OS: Windows 10/11
- .NET SDK: 9.x
- Windows SDK: 권장(디스플레이 API 헤더/가용성)
- 하드웨어: HDR(Advanced Color)을 지원하는 디스플레이/어댑터 필요
- 권한: 일반적으로 관리자 권한이 필요하지 않으나, 드라이버/OS 정책에 따라 호출이 거부될 수 있음

## 프로젝트 구조(Project Structure)
- HdrSwitcher.sln — 솔루션
- HdrSwitcher/ — WPF 앱 프로젝트
  - HdrSwitcher.csproj — 프로젝트 파일(UseWPF, AllowUnsafeBlocks)
  - App.xaml, App.xaml.cs — WPF 앱 엔트리
  - MainWindow.xaml, MainWindow.xaml.cs — 메인 UI 및 로직
  - Model/
    - DisplayItem.cs — 디스플레이 타깃 및 UI 선택 상태 모델
    - PendingItem.cs — 보류(적용 전) 토글 상태 모델
  - Services/
    - HdrServices.cs — Win32 상호 운용: 디스플레이 열거 및 HDR 상태 전환
  - NativeMethods.txt — CsWin32가 생성할 Win32 API 지정(Windows.Win32.*)
  - bin/, obj/ — 빌드 결과/중간 산출물

참고: CsWin32가 생성한 추가 소스는 빌드 중 로컬 Temp/SourceGeneratedDocuments 경로에 나타나며, 리포지토리에 커밋되지 않습니다.

## 진입점(Entry Points)
- WPF: App.xaml에서 StartupUri로 MainWindow.xaml을 지정
- 메인 UI 로직: MainWindow.xaml.cs
- HDR 동작: Services/HdrServices.cs

## 빌드(Build)
Windows PowerShell에서 실행:
- 복원/빌드(디버그):
  - dotnet build "HdrSwitcher.sln" -c Debug
- 릴리스 빌드:
  - dotnet build "HdrSwitcher.sln" -c Release

## 실행(Run)
디버거 부착 없이 앱 실행:
- dotnet run --project "HdrSwitcher/HdrSwitcher.csproj" -c Debug

의미 있는 결과를 얻으려면 최소 1개 이상의 HDR 지원 디스플레이가 연결된 시스템에서 실행해야 합니다.

## 스크립트/명령(Scripts and Commands)
별도의 스크립트 파일은 없습니다. .NET CLI 명령을 사용하세요.
- 빌드: dotnet build "HdrSwitcher.sln" -c Debug|Release
- 실행: dotnet run --project "HdrSwitcher/HdrSwitcher.csproj" -c Debug|Release

## 설정/환경 변수(Configuration and Environment Variables)
- 이 애플리케이션은 별도의 환경 변수를 필요로 하지 않습니다.
- TODO: 추후 로깅 구성이 도입될 경우 옵션 문서화

## 테스트(Testing)
이 리포지토리는 기본 테스트 프로젝트를 포함하지 않습니다. 임시 검증을 위해 아래와 같이 MSTest 프로젝트를 생성할 수 있습니다.

1) 임시 테스트 프로젝트 생성:
- HdrSwitcher.Tests/HdrSwitcher.Tests.csproj
  ```xml
  <Project Sdk="Microsoft.NET.Sdk">
    <PropertyGroup>
      <TargetFramework>net9.0</TargetFramework>
      <IsPackable>false</IsPackable>
      <Nullable>enable</Nullable>
      <IsTestProject>true</IsTestProject>
    </PropertyGroup>
    <ItemGroup>
      <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.11.1" />
      <PackageReference Include="MSTest.TestAdapter" Version="3.6.0" />
      <PackageReference Include="MSTest.TestFramework" Version="3.6.0" />
    </ItemGroup>
  </Project>
  ```
- HdrSwitcher.Tests/ExampleTest.cs
  ```csharp
  using Microsoft.VisualStudio.TestTools.UnitTesting;

  namespace HdrSwitcher.Tests;

  [TestClass]
  public class ExampleTest
  {
      [TestMethod]
      public void Sanity_Should_Pass()
      {
          Assert.IsTrue(true);
      }
  }
  ```

2) 솔루션에 테스트 프로젝트 추가:
- dotnet sln "HdrSwitcher.sln" add "HdrSwitcher.Tests/HdrSwitcher.Tests.csproj"

3) 테스트 실행:
- dotnet test "HdrSwitcher.sln" -c Debug

4) 선택 사항(정리):
- dotnet sln "HdrSwitcher.sln" remove "HdrSwitcher.Tests/HdrSwitcher.Tests.csproj"
- HdrSwitcher.Tests 디렉터리 삭제

테스트 가이드:
- UI가 없는 순수 로직을 분리하여 단위 테스트 범위를 최대화하세요.
- Win32 상호운용(HDR 토글 등)처럼 환경 의존성이 큰 코드는 ‘호출 파라미터 구성’과 ‘결과 해석’ 로직을 분리하여, 후자를 장치 없이도 단위 테스트할 수 있게 하세요.
- 네이티브 오류 코드를 감싸는 작은 헬퍼를 두면 실패 케이스를 Mock 없이도 쉽게 단언할 수 있습니다.

## 빌드/런타임 노트(Build/Runtime Notes)
- CsWin32가 노출하는 일부 네이티브 구조체는 unsafe 문맥이 필요할 수 있으므로 프로젝트에서 AllowUnsafeBlocks를 활성화했습니다.
- DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO 플래그 중 주요 비트:
  - 0x1 지원(Supported), 0x2 활성 요청(Requested Enabled), 0x8 강제 비활성(Force Disabled)
- UI는 “실효 활성”을 표시합니다: Requested Enabled && !Force Disabled.

## 한계 사항(Known Limitations)
- GPU 드라이버/OS 정책에 따라 호출이 실패할 수 있으며, 실패 시 16진수 오류 코드가 표시됩니다.
- 지원되지 않는 디스플레이 경로는 목록에서 제외됩니다.

## 라이선스(License)
- TODO: 리포지토리에 라이선스 파일이 없습니다. LICENSE 파일(MIT 등)을 추가하거나, 의도된 라이선스를 명시해 주세요.

## 감사(Acknowledgements)
- 강타입 P/Invoke 바인딩을 제공하는 Microsoft.Windows.CsWin32
- 보조 상호 운용을 위한 Vanara.PInvoke 라이브러리들

## 유지보수(Maintenance)
- NativeMethods.txt에 필요한 Win32 API를 추가하면, 빌드 시 CsWin32가 Windows.Win32.* 네임스페이스로 타입을 생성합니다.
- HdrSwitcher.csproj의 패키지 버전을 NuGet 최신 상태로 유지하세요.

## 타임스탬프
생성/업데이트: 2025-10-14 17:27 (로컬 시간).