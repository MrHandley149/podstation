# PodStation · Poddstation

A Windows podcast production app by [Lilltorp Utveckling](https://lilltorp.nu/utveckling). Choose Swedish or English for the interface and independently for each podcast. Recordings go through local FLAC conversion, Auphonic mastering, local speech recognition, a private Buzzsprout draft and an editorial review. Publication requires a separate confirmation.

**[Latest Windows release](https://github.com/MrHandley149/podstation/releases/latest)** · [Original 1.1 installer](https://raw.githubusercontent.com/MrHandley149/podstation/c98db829e371dce23328315cf9f57bc4e4af1d7f/PodStation-1.1-Setup.exe) · [SHA-256 for 1.1](SHA256SUMS.txt) · [AI handover](HANDOVER.md) · [Sanitized 1.0 source](https://github.com/MrHandley149/podstation/archive/refs/heads/v1.0-source.zip)

[![Security and Windows build](https://github.com/MrHandley149/podstation/actions/workflows/verify.yml/badge.svg?branch=main)](https://github.com/MrHandley149/podstation/actions/workflows/verify.yml)

## Automatic checks / Automatiska kontroller

[GitHub Actions](https://github.com/MrHandley149/podstation/actions/workflows/verify.yml) runs on pushes to main, pull requests targeting main, version tags starting with v, Mondays at 05:27 UTC and manual dispatch. The [workflow](.github/workflows/verify.yml) uses a standard Windows runner only while the repository is public. The verify job has read-only repository access. It does not use podcast accounts, signing services, Actions caches or uploaded build artifacts.

1. Gitleaks checks the fetched Git history and working tree for secrets, with redacted output.
2. pip-audit checks the pinned Python dependencies. Bandit blocks medium and high severity Python findings.
3. The synthetic flow tests and PowerShell editor self-tests run without live podcast services.
4. The Windows build compiles the unsigned installer, checks the embedded file list and source matches, and tests hash rejection. The run summary records the build SHA-256. Build timestamps may differ. Use the published checksum for the actual release.

**Svenska** — Klicka på statusmärket för att se körningarna. Vid fel öppnar du jobbet **verify** och steget som markerats rött. Välj **Run workflow** för att köra manuellt. Testbygget raderas med körmiljön. En ny versionstagg startar även publiceringen efter godkända kontroller.

### Automatic GitHub Releases / Automatisk publicering

Push a **new stable version tag** such as `v1.2` or `v1.2.1` on a commit already in main. Only tag reviewed code. Pushing a tag is a request to publish. Create and push one version at a time. The tag must be newer than the latest published release. Tag pushes made with the built-in Actions token do not normally trigger a new run.

The **verify** job runs first, including a simulated release with dummy responses. Only after success may the **publish** job run on a new tag push in the original public repository. It stamps temporary source copies with the tag version and rebuilds and checks the unsigned installer on a fresh standard runner. No build artifacts are stored between jobs. Only the release job receives repository write permission. It creates a draft and compares the SHA-256 of every uploaded file with the local installer, checksum file and MIT license before publishing. Check the [latest release](https://github.com/MrHandley149/podstation/releases/latest) for the corresponding checksum. The checksum at the repository root belongs to the original 1.1 release.

If an upload or verification fails, inspect the draft before retrying. The workflow never overwrites an existing release. Manual dispatch, scheduled checks, ordinary pushes and pull requests do not publish. The simulation tests the success path and refuses changed assets, older versions and manual invocations. It does not test GitHub's live write permissions.

**Svenska** — Skicka en ny versionstagg från en granskad commit på huvudgrenen. GitHub publicerar först när säkerhetsgranskningen, testerna och byggkontrollerna är godkända. Hämta installationsfil och kontrollsumma från samma utgåva.

## Kom igång på svenska

1. Använd Windows 11 x64 med .NET Framework 4.8, Microsoft Edge WebView2 Runtime och Visual C++ x64 Runtime. Avsätt minst 4 GB ledigt utrymme plus plats för avsnitt. Installationen hämtar ungefär 1,3 GB. Hämta installationsfilen och SHA256SUMS.txt från samma utgåva. Exemplen nedan gäller 1.1. Installationsprogrammet är osignerat. Kör det som vanlig användare.
2. Öppna installationsfilen, svara **y** och vänta på **Installed**. Starta **PodStation 1.1** från Start-menyn. Appen läser inte in någon annans konton, poddar eller gamla jobb.
3. Öppna **Inställningar**. Lägg till din podd med egna API-nycklar för Buzzsprout och Auphonic. Välj rätt destination, preset, språk och eventuella redaktörsregler. Anslut ChatGPT med ditt eget konto. Kontrollera att extrakrediter är avstängda.
4. Välj WAV eller FLAC på minst 40 sekunder. Granska kostnader, destination och innehåll innan du startar. Ett privat utkast skapas under produktionen. **Spara utkast på Buzzsprout** uppdaterar texten privat. **Publicera nu** kräver en separat bekräftelse.
5. Vill du anpassa appen med din AI? Öppna **Om → Öppna överlämningen på GitHub** eller [kopiera prompten](HANDOVER.md). Där finns också den rensade källkoden till 1.0.

## Installation and first run

Use 64-bit Windows 11 on x64, .NET Framework 4.8, [WebView2 Evergreen Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) and [Microsoft VC++ x64 runtime](https://aka.ms/vs/17/release/vc_redist.x64.exe). Allow 4 GB free plus working space for episodes. Internet is required. The installer is **unsigned**. Compare the file with SHA256SUMS.txt from the same release before running. The example below is for 1.1. A checksum detects differences and does not authenticate the publisher. Stop on mismatch. Do not disable Windows security tools.

```powershell
Get-FileHash .\PodStation-1.1-Setup.exe -Algorithm SHA256
```

Run as the current user, enter **y**, wait for **Installed**, then open **PodStation 1.1** from Start. The bootstrapper downloads approximately 1.3 GB. It uses isolated Python 3.14.11 and PowerShell 7.7.1, two speech models and hash-locked wheels. No global Python or PowerShell installation is required. See [runtime downloads](downloads.txt) and [Python lock file](requirements.txt).

The initial language is Swedish. Open **Inställningar → Språk / Language** to switch. In **Settings**, add your own podcast, supply your Auphonic and Buzzsprout keys, select your show and a single-track preset producing one MP3, and connect your own ChatGPT account. Keep extra credits off. Use a preset without cuts, webhooks, external transcription or publishing services. If using intro and outro, select matching local MP3 files. Public builds retain the master including provider branding. No private reference audio is supplied.

Choose WAV or FLAC, at least 40 seconds. Check the destination and terms of each service before starting. **Saving** updates a private draft. **Publishing** is a distinct, confirmed operation. Check editorial suggestions against the recording. If a provider write is uncertain, check that same remote production or episode before retrying.

## Privacy and security boundaries

- No bundled API keys, personal account bindings, episode data, personal email addresses or browser profiles. The public website is the contact channel. For development, start from the [handover](HANDOVER.md), never from a working user profile.
- Windows DPAPI protects saved API credentials and editor tokens for the current user. This does not protect against other code running as that user. Local audio, drafts, rules and transcripts are not application-encrypted. Use a trusted Windows account, disk encryption and private backups.
- Starting production sends audio and possibly your jingles to Auphonic, mastered audio to Buzzsprout and the transcript, show name and editorial rules to the ChatGPT editor. Local WebView2 sessions read service allowance and plan controls. This depends on third-party UI, account access and model availability. Services may change or charge for use. Verify your terms and permissions. Missing checks can stop a job.
- Install location is `%LOCALAPPDATA%\Programs\PodStation\1.1`. To uninstall, close the app and remove that version folder and its Start shortcut. A failed install may leave a stage folder. Review its path before cleanup. User data is separate in `%LOCALAPPDATA%\PodStation Public` and `%LOCALAPPDATA%\PodStation Public Auth`. Back up any wanted episodes before deleting local data. Revoke external authorizations separately. Uninstalling does not delete remote content.
- Report security concerns through [Lilltorp Utveckling](https://lilltorp.nu/utveckling). Do not post recordings, tokens, private URLs or raw logs in public issues.

## Test report · Release 1.1

Tested on Windows x64. These are first-party checks, not independent certification. The release process draws on [NIST SSDF](https://csrc.nist.gov/pubs/sp/800/218/final), [Microsoft SDL](https://learn.microsoft.com/en-us/security/engineering/sdl/) and [SLSA](https://slsa.dev/spec/v1.2/). No conformance level is claimed.

| Scope | Tool and method | Result |
| --- | --- | --- |
| Source and history | Gitleaks 8.30.1 with redaction, manual review of account IDs, paths, fixtures and Git file list | No detected secrets in release history. Private production profiles and legacy migration data excluded. |
| Python | Bandit 1.9.4 over src | 0 high, 0 medium, 14 low. Reviewed six B404 imports and eight B603 process invocations. Helpers use fixed paths and argument lists. No shell interpolation of podcast data. |
| Dependencies | pip-audit 2.10.1 against all 24 pinned Python distributions | No known advisories reported at scan time. This does not cover every bundled native component. |
| Installer integrity | SHA-256 manifests, negative hash test, verify.ps1, Microsoft Authenticode | Wrong hash rejected. Verified the 23 payload entries and compared nonbinary entries with source. Three WebView2 DLL signatures valid. |
| Malware scan | Microsoft Defender custom scans with remediation disabled | No threats reported for src, the final installer or the installed test folder. |
| Installation | Setup --test in a new directory, same Windows host | Download, verification, extraction, isolated runtimes, audio decoding and editor self-tests passed. No Start shortcut created in test mode. |
| Production logic | Python unittest, synthetic WAVs and simulated services | 16 passed including recovery, duplicate and changed files, wrong IDs, external routes, insufficient balance, private drafts and publication guards. No real episode published. |
| Speech | Embedded Python, faster-whisper 1.2.1, PyAV 18.1.1, CPU | Synthetic English sentence transcribed correctly. Swedish model loaded. PyAV 19 failed the initial decoding test and was replaced before release. |
| UI and access | Instrumented WPF launch, empty settings, Windows ACL check, PowerShell self-test | Swedish and English About and Settings opened and closed. Empty podcast list, private workspace permissions, DPAPI round trip, OAuth test vectors and incomplete stream rejection checked. |

**Still unverified** — a separate clean Windows machine, normal Start-menu shortcut creation, a full live production with a new user's service accounts, current account eligibility, independent penetration testing, publisher signature and reproducible build provenance. The download checks rely on the trustworthiness of this repository. A clean scan is not a guarantee of safety.

## Build and reproduce

Review scripts first. Use a clean checkout of the 1.1 source on Windows x64 with .NET Framework 4.8, PowerShell 7, Python 3.14 x64 and Git. The build downloads Microsoft's pinned WebView2 SDK from NuGet. The setup payload uses an explicit allowlist. The installer is distributed on the separate [downloads-1.1 branch](https://github.com/MrHandley149/podstation/tree/downloads-1.1). Its SHA-256 was compared after downloading it back from GitHub. A rebuild may have different timestamps and hashes.

```powershell
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install --only-binary=:all: --require-hashes -r requirements.txt
.\.venv\Scripts\python.exe -B test_flow.py
.\build.ps1
.\verify.ps1
.\build\PodStation-1.1-Setup.exe --self-test
.\build\PodStation-1.1-Setup.exe --test
```

With the audit utilities installed separately, run these from the repository root. Do not commit generated audit results or user data.

```powershell
gitleaks git . --redact
bandit -r src
pip-audit --no-deps --disable-pip -r requirements.txt
```

Speech models are downloaded from [KBLab](https://huggingface.co/KBLab/kb-whisper-small) and [Systran](https://huggingface.co/Systran/faster-whisper-small.en). Review their model cards and applicable terms. See [WebView2 license](WebView2-LICENSE.txt) and [notices](WebView2-NOTICE.txt). Third-party software, models and cloud services remain subject to their own terms.

## License / Licens

Lilltorp Utveckling licenses the original PodStation source code and AI handover under the [MIT License](LICENSE). You may use, modify and distribute them, including commercially. Keep the copyright and permission notice in copies or substantial portions.

Poddstations egen källkod och AI-överlämning omfattas av [MIT-licensen](LICENSE). Du får använda, ändra och sprida materialet även kommersiellt. Behåll upphovsrätts- och licenstexten i kopior och väsentliga delar.

Third-party software, models, services and user audio are outside this grant. Their respective terms apply.
