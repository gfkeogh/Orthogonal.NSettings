using System;
using System.Reflection;
using System.Runtime.InteropServices;

[assembly: CLSCompliant(true)]
#if DEBUG
[assembly: AssemblyConfiguration("Debug")]
#else
[assembly: AssemblyConfiguration("Release")]
#endif
[assembly: AssemblyCompany("Orthogonal Programming")]
[assembly: AssemblyProduct("NSettings")]
[assembly: AssemblyCopyright("This project/application is not subject to any copyright restrictions. The author Greg Keogh <gfkeogh@gmail.com> has published the project in the public domain in case it may have educational value or assist the productivity of other software developers. Please send bug reports, suggestions or enhancements to the author.")]
[assembly: ComVisible(false)]
[assembly: AssemblyVersion("4.0.0")]
[assembly: AssemblyFileVersion("4.0.0")]
[assembly: AssemblyTitle("Azure Table Tests")]
[assembly: AssemblyDescription("A unit test library over the Azure Table settings processor.")]
[assembly: Guid("9e87d91e-6792-4a27-8c8f-6cd8581f4700")]
