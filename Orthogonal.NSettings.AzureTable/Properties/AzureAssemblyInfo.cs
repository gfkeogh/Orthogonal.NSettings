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
[assembly: AssemblyVersion("1.0.3")]
[assembly: AssemblyFileVersion("1.0.3.0")]
