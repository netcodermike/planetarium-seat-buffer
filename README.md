# Planetarium Seat Buffer

Allocate consecutive seat blocks while honoring reserved empty gaps, then report groups that do not fit.

![Sample run from Planetarium Seat Buffer](docs/demo.webp)

## Run

Install .NET 8 SDK and runtime. Run these commands from the repository root.

```sh
dotnet build --nologo
dotnet bin/Debug/net8.0/App.dll sample.json
```

Replace `sample.json` with a JSON file following the same structure. The app prints a JSON report to standard output.

Enter rows in priority order, marking any seats that must stay empty. Each group is assigned the first available contiguous block in the supplied order, with the chosen empty-seat buffer before the next group in the same row. A seat reserved to stay empty can count toward this buffer. Reorder the groups or rows to explore another arrangement. A count of unused unreserved seats includes seats that must act as buffers for this arrangement.

## Verify

Run `python check.py` with Python 3.11 or newer after the build step when applicable. The check verifies the bundled scenario and confirms that an invalid input returns an error.
