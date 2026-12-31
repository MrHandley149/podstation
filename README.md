# PodStation / Poddstation · 1.0 source

This privacy-adapted development snapshot is the starting point for the [AI handover](HANDOVER.md). It excludes user-specific settings, historical recordings and reference files. It contains portability and privacy fixes, so it will not reproduce the original private executable byte for byte.

For the desktop installer, build scripts, test report and third-party requirements, see [version 1.1](https://github.com/MrHandley149/podstation/tree/main). On Windows x64, run the tests using Python 3.14 in an isolated virtual environment with the hashed packages in requirements.txt.

```powershell
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install --only-binary=:all: --require-hashes -r requirements.txt
.\.venv\Scripts\python.exe -B test_flow.py
```
