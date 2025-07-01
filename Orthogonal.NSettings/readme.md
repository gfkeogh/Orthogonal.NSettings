The `Orthogonal.NSettings` package contains a lightweight library for persisting application settings.

The library was created back in the earliest days of [.NET][dotnet] and is now probably redundant due to framework evolution, but it is used in some live applications and therefore remains available.

Full source code for the library is available in the [Orthogonal.NSettings][devops] Azure DevOps repository. The repository Wiki page contains a full description of the library and its usage.

In June 2025, a modern library project and package named `Orthogonal.NSettings.AzureTable` was created to have a similar API to this library, but it uses asynchronous calls to use an Azure Table as the backing storage.

[dotnet]: https://en.wikipedia.org/wiki/.NET_Framework
[devops]: https://dev.azure.com/orthogonal/Orthogonal.NSettings