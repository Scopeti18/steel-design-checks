# Steel Design Checks

[Ghid în română](README.ro.md) · [Anleitung auf Deutsch](ANWENDUNG.md) · Windows · C# / WPF · Prototype 0.6

**[Download the latest Windows release](https://github.com/Scopeti18/steel-design-checks/releases/latest)**. Choose `SteelDesignChecks-Windows.zip` for the app, examples and reports or `SteelDesignChecks.exe` for just the app. The executable is unsigned. Compare the SHA-256 hash of your download with `SHA256SUMS.txt` on the same release page.

Steel Design Checks lets you inspect individual steel members, transverse stiffeners and connections on a Windows desktop. Enter the design forces and moments, choose a section and follow each check from the section drawing to a PDF report. The app works offline in Romanian and Swiss Standard German.

> **Scope.** This prototype implements selected checks from first-generation Eurocode 3 and SIA 263:2013. Supply the results of your own structural analysis and load combinations. A utilisation below 100% covers only the checks shown. Have a qualified engineer independently verify the inputs, assumptions, applicable standards and results before using them in design.

![Romanian interface showing a HEA 200 section, applied forces and utilisation for each check](docs/combined.png)

## Try the HEA 200 example

1. Start `SteelDesignChecks.exe` from the extracted portable package. To build the package yourself, follow the Windows instructions below.
2. Press **Ctrl+O** and open [Stabilitate-EC3.metal](examples/Stabilitate-EC3.metal). The example uses an S355 section under 420 kN of compression, bending about both axes and shear.
3. Check the last row of the interaction results. The example displays **88.2%**, with **88.17%** in the details. Change the unbraced length to see how the elastic critical moment and the checks change.
4. Press **F1** to explore the deformation guide or **Ctrl+E** to export the current calculation. Use **Ctrl+Shift+S** to save a separate copy of the input file.

## What you can explore

| Question | Example |
| --- | --- |
| How does shear affect bending resistance in the two methods? | Open the same HEB 180 case in [EC3](examples/My-Vz-EC3.metal) and [SIA](examples/My-Vz-SIA.metal). |
| How does a local load enter an I-section web? | Inspect an [end support](examples/Rigidizari-EC3.metal) or an [interior point load](examples/Steifen-SIA.metal) in the stiffener module. |
| Which assumptions enter a connection check? | Review [bolt shear](examples/Suruburi-M20.metal) or a [double fillet weld](examples/Doppelkehlnaht.metal) in the PDF report. |

The guide illustrates 32 phenomena. Move the slider to compare the original outline with the displaced shape. The diagrams exaggerate deformations for teaching purposes. They do not predict displacements under the entered loads.

![German guide showing lateral displacement and twist of an I-section beam alongside its original outline](docs/guide-Lateral-mid-de.png)

## Build and test on Windows

Use 64-bit Windows with Windows PowerShell 5.1, .NET Framework 4.8 and the standard Windows fonts, including Arial regular and bold for PDF export. The build uses the .NET Framework C# compiler and WPF assemblies installed with Windows. It downloads no packages.

From the source folder, run the following command in PowerShell.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1 -Package
```

The script compiles the app, tests the calculations and interface, and reopens the portable package to check all 12 examples and their reports in both languages. Extract `dist\SteelDesignChecks-Windows.zip` and run `SteelDesignChecks.exe`. The executable is unsigned.

For development, use `-Test` in place of `-Package` to skip packaging. The test run writes screenshots and sample reports to `build\`. Omitting both switches builds just the executable in `dist\`.

## Publishing a Windows release

Push the tested changes to `main` and wait for the [Windows checks](https://github.com/Scopeti18/steel-design-checks/actions/workflows/windows.yml) to pass. Use the first three components of `AssemblyVersion` in `src/App.cs` for the release tag. Keep the fourth component at zero. Update the displayed version and documentation with each new version.

For example, to publish version 0.6.0 from a clean checkout of the intended commit on `main`, run the following in PowerShell. Use a fresh tag for each version.

```powershell
git fetch origin main --tags
.\build.ps1 -Package
.\scripts\Prepare-Release.ps1 -Tag v0.6.0
git tag -a v0.6.0 -m "Steel Design Checks v0.6.0"
git push origin refs/tags/v0.6.0
```

Only the new version tag starts publication. GitHub Actions rebuilds and tests that commit, checks the executable version and verifies that the commit belongs to `origin/main`. A separate job verifies the transferred files and publishes the EXE, ZIP and SHA-256 checksums. Pull requests, branch pushes and manual test runs only run the checks.

## Contributing

To report a calculation discrepancy, include the app version, standard and edition, section, inputs with units, expected and actual values, and an independent reference. Use a minimal example with fictitious project details. Please omit client files and scans of standards.

For a calculation change, add a regression case in `tests\`, document the assumptions and run the package test. The [Romanian](README.ro.md) and [German](ANWENDUNG.md) guides describe the supported cases and limitations.

## Code and data

The project's original code and documentation are available under the [MIT License](LICENSE). The app includes 499 section profiles. The [rolled section notes](data/SOURCES.md), [additional series](data/EXTRA.md) and [beam properties](data/BEAM.md) identify sources, units and calculations. The MIT license grants no rights over third-party catalogues, standards or fonts. Consult the cited sources for their terms of use.
