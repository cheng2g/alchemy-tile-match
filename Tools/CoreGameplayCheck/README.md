# Core gameplay checks

From the Unity project root, run:

```powershell
dotnet run --project Tools/CoreGameplayCheck/CoreGameplayCheck.csproj
```

The checks use the shipped level JSON and the production model, state manager, and progress model. They validate all ten static level files, a no-booster solution for each level, layer blocking, match resolution, reachable failure, Retry, one-time rewards, sequential unlocks, content unlock milestones, and progress restoration. They run without Unity or external NuGet packages. UI layout, pointer input, and PlayerPrefs persistence still require Play Mode verification in the Unity Editor.
