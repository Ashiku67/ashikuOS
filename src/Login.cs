using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;

namespace AshikuOS
{
    // Opening at login. Windows starts what is in the Startup folder last, one program after the other, which can take minutes.
    // A task of the person's own (no administrator rights) starts at once. The shortcut stays as a second way in, and as the switch people know from Task Manager.
    static class Login
    {
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        static string Name { get { return "ashikuOS at login (" + Environment.UserName + ")"; } }
        static dynamic Folder() { dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service")); s.Connect(); return s.GetFolder("\\"); }
        static dynamic Find(dynamic f) { try { return f.GetTask(Name); } catch (Exception) { return null; } }

        // Switched off in Task Manager or Windows Settings: that counts for the task too.
        static bool Off { get { try { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder")) { var b = k == null ? null : k.GetValue("ashikuOS.lnk") as byte[]; return b != null && b.Length > 0 && (b[0] & 1) == 1; } } catch { return false; } } }

        public static void Keep(string exe)
        {
            try
            {
                if (Off) { Drop(); return; } dynamic f = Folder(), t = Find(f); if (t != null) { dynamic a = t.Definition.Actions.Item(1); if (string.Equals((string)a.Path, exe, StringComparison.OrdinalIgnoreCase)) return; }
                string me = System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
                f.RegisterTask(Name, "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"><RegistrationInfo><Author>ashikuOS</Author><Description>Opens ashikuOS as soon as you log in. Switch it off in System Settings, General.</Description></RegistrationInfo>" +
                    "<Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + me + "</UserId></LogonTrigger></Triggers><Principals><Principal id=\"Author\"><UserId>" + me + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>LeastPrivilege</RunLevel></Principal></Principals>" +
                    "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><AllowHardTerminate>false</AllowHardTerminate><IdleSettings><StopOnIdleEnd>false</StopOnIdleEnd><RestartOnIdle>false</RestartOnIdle></IdleSettings><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>4</Priority></Settings>" +
                    "<Actions Context=\"Author\"><Exec><Command>" + SecurityElement.Escape(exe) + "</Command><Arguments>--login</Arguments><WorkingDirectory>" + SecurityElement.Escape(Path.GetDirectoryName(exe)) + "</WorkingDirectory></Exec></Actions></Task>", 6, null, null, 3);
            }
            catch (Exception e) { Conf.Log(e); /* the shortcut still opens it, only later */ }
        }
        public static void Drop() { try { dynamic f = Folder(); if (Find(f) != null) f.DeleteTask(Name, 0); } catch (Exception e) { Conf.Log(e); } }

        // So early the Windows desktop may not be there yet, and the taskbar can only be put away once it is.
        public static void WaitForWindows() { for (int i = 0; i < 400 && (N.FindWindow("Shell_TrayWnd", null) == IntPtr.Zero || GetShellWindow() == IntPtr.Zero); i++) Thread.Sleep(50); }
    }
}
