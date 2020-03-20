if "%UTYHOME%"=="" goto :eof
nuget pack Orthogonal.NSettings.csproj -Verbosity Detailed -OutputDirectory \\CONDOR\shared\Nuget\orthogonal
pause