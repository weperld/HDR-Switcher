# HdrSwitcher

Windows WPF(.NET 9)에서 Win32 디스플레이 API를 사용해 연결된 디스플레이의 HDR(Advanced Color)을 디스플레이별로 조회/전환하는 간단한 유틸리티입니다. CsWin32로 생성된 강타입 P/Invoke를 사용합니다.

## 주요 기능 (Features)
- 디스플레이 열거(QueryDisplayConfig) 및 장치 이름 표시
- HDR 지원 여부 표시
- 디스플레이별 HDR 켜기/끄기 토글
- 보류(pending) 패널에서 변경사항을 모아 일괄 적용
- 실패 시 디스플레이별 오류 코드(16진수) 표시 및 재조회로 UI 동기화

## 요구 사항 (Requirements)
- Windows 10/11
- .NET SDK 9.x (Windows SDK 설치 권장)
- HDR(Advanced Color) 지원 디스플레이/그래픽 어댑터
- 관리자 권한은 일반적으로 불필요하지만, 드라이버/OS 정책에 따라 호출이 거부될 수 있음

## 빠른 시작 (Quick Start)
- 빌드
  - PowerShell: dotnet build "HdrSwitcher.sln" -c Debug
- 실행
  - PowerShell: dotnet run --project "HdrSwitcher/HdrSwitcher.csproj" -c Debug

의미 있는 결과를 위해서는 최소 1대 이상의 HDR 지원 디스플레이가 필요합니다.

## 프로젝트 구조 (Project Structure)
- HdrSwitcher.sln — 솔루션
- HdrSwitcher/ — WPF 앱
  - HdrSwitcher.csproj — UseWPF, AllowUnsafeBlocks
  - App.xaml(.cs) — 앱 엔트리
  - MainWindow.xaml(.cs) — 메인 UI/로직
  - Model/
    - DisplayItem.cs — 디스플레이 상태 + UI 선택
    - PendingItem.cs — 보류(적용 전) 토글 상태
  - Services/
    - HdrServices.cs — 디스플레이 열거/HDR 전환 Win32 호출
  - NativeMethods.txt — CsWin32로 생성할 Win32 API 목록

참고: CsWin32가 생성한 파일은 빌드 중 임시 폴더에 생성되며 저장소에 커밋되지 않습니다.

## 테스트 (Testing)
기본 테스트 프로젝트는 포함되어 있지 않습니다. 임시로 MSTest 프로젝트를 추가해 검증할 수 있습니다.

1) 테스트 프로젝트 생성
- 파일: HdrSwitcher.Tests/HdrSwitcher.Tests.csproj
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
- 파일: HdrSwitcher.Tests/ExampleTest.cs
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

2) 솔루션에 추가 / 실행 / 정리
- 추가: dotnet sln "HdrSwitcher.sln" add "HdrSwitcher.Tests/HdrSwitcher.Tests.csproj"
- 실행: dotnet test "HdrSwitcher.sln" -c Debug
- 정리(선택): dotnet sln "HdrSwitcher.sln" remove "HdrSwitcher.Tests/HdrSwitcher.Tests.csproj" && 테스트 폴더 삭제

테스트 팁
- UI 없는 순수 로직을 분리해 단위 테스트 범위를 확보하세요.
- 환경 의존적인 Win32 호출은 ‘호출 파라미터 구성’과 ‘결과 해석’ 로직을 분리해, 해석 부분을 단위 테스트로 검증하세요.
- 네이티브 오류코드 래퍼를 두면 실패 시나리오를 Mock 없이도 단언하기 쉽습니다.

## 동작 노트 (Notes)
- AllowUnsafeBlocks가 필요할 수 있습니다(C# unsafe 문맥).
- DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO 주요 비트
  - 0x1 지원(Supported), 0x2 활성 요청(Requested), 0x8 강제 비활성(ForceDisabled)
- 참고: ‘실효 활성’ 해석 기준은 Requested && !ForceDisabled이나, 현재 UI는 이 상태를 표시하지 않습니다.

## 한계 (Limitations)
- GPU 드라이버/OS 정책에 따라 호출이 실패할 수 있음(오류코드 16진수 표시)
- HDR 미지원 경로도 목록에 표시되며 흐리게 표시되고 조작은 비활성화됨


## 감사 (Acknowledgements)
- Microsoft.Windows.CsWin32 — 강타입 P/Invoke
- Vanara.PInvoke.Gdi32/User32 — 보조 상호운용 라이브러리

## 유지보수 (Maintenance)
- 필요한 Win32 API는 NativeMethods.txt에 추가 → 빌드 시 Windows.Win32.* 네임스페이스로 생성
- NuGet 패키지 버전을 주기적으로 갱신

## 타임스탬프
업데이트: 2025-10-15 13:07 (로컬 시간)

---

## 아이콘/이미지 자산 (Assets)
- 이 저장소에는 직접 생성한 HDR 토글 아이콘(SVG)이 포함되어 있습니다.
  - 경로: `HdrSwitcher/Assets/hdr-toggle.svg`
  - 목적: 앱 아이콘/버튼/배너 등에서 재사용 가능한 벡터 아트
- PNG/ICO로 내보내기 가이드(선택):
  - Inkscape 사용 시(권장)
    - 256px PNG: `inkscape ".\HdrSwitcher\Assets\hdr-toggle.svg" -o ".\HdrSwitcher-256.png" -w 256 -h 256`
    - 128/64/32도 동일하게 `-w`/`-h`만 변경
  - ImageMagick 사용 시
    - 256px PNG: `magick convert ".\HdrSwitcher\Assets\hdr-toggle.svg" -background none -resize 256x256 ".\HdrSwitcher-256.png"`
  - ICO로 묶기(여러 크기)
    - `magick ".\HdrSwitcher\Assets\hdr-toggle.svg" -define icon:auto-resize=256,128,64,48,32,16 ".\HdrSwitcher\Assets\app.ico"`
- WPF에서 아이콘 적용 팁
  - `.ico` 파일을 만든 경우 `MainWindow.xaml`의 루트에 `Icon="Assets/app.ico"`를 지정하면 창/작업 표시줄 아이콘으로 사용됩니다.

