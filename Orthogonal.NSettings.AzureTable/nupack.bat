if "%UTYHOME%"=="" goto :eof
nuget pack Orthogonal.NSettings.AzureTable.csproj -Verbosity Detailed -OutputDirectory \\CONDOR\shared\Nuget\orthogonal
pause