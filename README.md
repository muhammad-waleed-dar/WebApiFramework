# WebApiFramework

## Install the package

```powershell
dotnet pack src/WebApiFramework -c Release -o nupkgs
dotnet add <YourApi> package DI322.WebApiFramework --version 1.0.0 --source ./nupkgs
```

In `Program.cs`: `builder.AddFramework();` and `app.UseFramework();`.
Add a `"Framework"` section to `appsettings.json`.
