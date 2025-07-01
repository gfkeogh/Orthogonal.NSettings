The `Orthogonal.NSettings.AzureTable` package contains a lightweight library for persisting application settings using an Azure Storage Table as the backing storage.

Full source code for the library is available in the [Orthogonal.NSettings][devops] Azure DevOps repository. The repository Wiki page contains a full description of the library and its usage.

The API of the library is designed to be as similar as possible to the legacy `Orthogonal.NSettings` library that uses either an XML file or the Registry as the backing storage. The new library API is asynchronous because it calls into the asynchronous Azure library APIs.

[devops]: https://dev.azure.com/orthogonal/Orthogonal.NSettings