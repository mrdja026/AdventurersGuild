param([switch]$Film)
$ErrorActionPreference='Stop'
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.ComponentModel;
public static class GuildTest {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Startup {
  public int cb;
  public string reserved,desktop,title;
  public int x,y,w,h,charsX,charsY,fill,flags;
  public short show,len;
  public IntPtr ptr,input,output,error;
 }
 [StructLayout(LayoutKind.Sequential)] struct Info {public IntPtr process,thread; public int pid,tid;}
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr CreateDesktop(string name,IntPtr device, IntPtr mode,int flags,int access,IntPtr attributes);
 [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr desk);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool CreateProcess(string exe, string cmd,IntPtr pa,IntPtr ta,bool inherit,int flags,IntPtr env,string dir,ref Startup startup,out Info info);
 [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
 [DllImport("kernel32.dll")] static extern int WaitForSingleObject(IntPtr h,int timeout);
 [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr h,out int code);
 public static int Run(string exe,string dir,string args) {
   var si=new Startup{cb=Marshal.SizeOf(typeof(Startup)),desktop="GuildPreview"+Guid.NewGuid().ToString("N")};
   var desk=CreateDesktop(si.desktop,IntPtr.Zero,IntPtr.Zero,0,0x1FF,IntPtr.Zero);
   if(desk==IntPtr.Zero) throw new Win32Exception();
   try {
    Info pi;
    if(!CreateProcess(exe,"GuildWeek.exe "+args,IntPtr.Zero,IntPtr.Zero,false,0,IntPtr.Zero,dir,ref si,out pi)) throw new Win32Exception();
    CloseHandle(pi.thread);
    Console.WriteLine("Test process "+pi.pid);
    WaitForSingleObject(pi.process,170000);
    int result;
    GetExitCodeProcess(pi.process,out result);
    CloseHandle(pi.process);
    return result;
   } finally {CloseDesktop(desk);}
 }
}
'@
$exe=(Resolve-Path "$PSScriptRoot/work/camera/GuildWeek.exe").Path
$options="-force-d3d12 -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -guildSmoke -logFile `"$PSScriptRoot\work\Render.log`""
if (!$Film) {$options+=' -sample'}
$result=[GuildTest]::Run($exe,$PSScriptRoot,$options)
Get-Content "$PSScriptRoot/work/Render.log" | Select-String 'FILM COMPLETE|FAIL |Exception|Error' | Select-Object -First 15
exit $result
