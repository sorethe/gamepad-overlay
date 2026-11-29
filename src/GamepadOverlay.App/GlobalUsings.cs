// The app references both WPF and WinForms. Their implicit global usings
// include System.Drawing and System.Windows.Forms, which collide with WPF
// types (Brush, Color, Pen, Application, KeyEventArgs, ...). Keep the common
// BCL set here and use explicit usings for the UI frameworks.
global using System;
global using System.Collections.Generic;
global using System.IO;
global using System.Linq;
global using System.Threading;
global using System.Threading.Tasks;
