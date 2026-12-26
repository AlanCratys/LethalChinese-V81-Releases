# Build from source

Use .NET SDK 8, Lethal Company V81 and BepInEx 5.4. Game and loader libraries are local build prerequisites and are not included. Run commands from the directory containing this file.

Copy BepInEx.dll and 0Harmony.dll from BepInEx/core into lib/ next to this file. Run dotnet build src/LethalChinese -c Release -p:GameDir="D:\Steam\steamapps\common\Lethal Company". Test via dotnet run --project tests/LocaleSmoke -c Release. Use the included pre-baked PNG files. Do not run the historical texture processing scripts during packaging. Never add local fonts or merged dictionaries.

For a Thunderstore archive, install Python 3.11+ and tcli 0.2.4. Set GameDir and BepInExDir as environment variables when overriding defaults. Run python package.py from the repository. The script validates the runtime-only ZIP in dist/. It does not publish. To regenerate the supplied icon on Windows, run thunderstore/icon.ps1 with the package name as its argument.

The original code by ALAN_TEAM and the icon generator are released under GPL-3.0-only, without warranty. Keep LICENSE and NOTICE.md with the corresponding source. See README.md for installation.

LethalChinese starts at 0.1.0. Increment the patch component once per published release (0.1.1, 0.1.2). Keep local rebuilds on the same version.

Bundled font: use the checked-in WenKaiV81-Regular.ttf subset derived from LXGW WenKai v1.530, with SHA-256 and OFL attribution documented in PROVENANCE.md. Developer checkouts store it in assets/fonts/.

Keep the 86 verified PNG/JPG texture and patch files under assets/textures/. The build checks texture-hashes.json.
