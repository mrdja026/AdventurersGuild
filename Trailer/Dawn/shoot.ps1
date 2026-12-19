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
    WaitForSingleObject(pi.process,360000);
    int result;
    GetExitCodeProcess(pi.process,out result);
    CloseHandle(pi.process);
    return result;
   } finally {CloseDesktop(desk);}
 }
}
'@
$unity=(Resolve-Path "$PSScriptRoot/../../Unity").Path
$work="$unity/Logs/DawnTrailer"
$testing="$unity/Builds/Testing"
$exe=(Resolve-Path -LiteralPath "$testing/GuildWeek.exe").Path
$dll=(Resolve-Path -LiteralPath "$testing/GuildWeek_Data/Managed/Guild.Unity.dll").Path
python -I -B "$PSScriptRoot/prepare.py"
if ($LASTEXITCODE -ne 0) {throw "Source or build mismatch"}
if (Get-Process -Name GuildWeek -ErrorAction SilentlyContinue | Where-Object { !$_.Path -or $_.Path -eq $exe }) {throw "Testing player in use"}
$run=Join-Path $work ([DateTime]::Now.ToString("yyyyMMdd-HHmmss"))
New-Item -ItemType Directory -Path $run | Out-Null
Write-Output $run
$original=(Get-FileHash -LiteralPath $dll).Hash
Copy-Item -LiteralPath $dll -Destination "$run/original.dll"
if ((Get-FileHash -LiteralPath "$run/original.dll").Hash -ne $original) {throw "Backup failed"}
$camera=(Get-FileHash -LiteralPath "$work/Guild.Unity.dll").Hash
$options="-force-d3d12 -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -guildSmoke -dawn -logFile `"$run/Render.log`""
if ($Film) {$options+=' -film'}
try {
    Copy-Item -LiteralPath "$work/Guild.Unity.dll" -Destination $dll -Force
    $result=[GuildTest]::Run($exe,$run,$options)
} finally {
    if ((Get-FileHash -LiteralPath $dll).Hash -ne $camera -or (Get-Process -Name GuildWeek -ErrorAction SilentlyContinue | Where-Object Path -eq $exe)) {throw "Testing changed or running. Original saved under $run"}
    Copy-Item -LiteralPath "$run/original.dll" -Destination $dll -Force
    python -I -B "$PSScriptRoot/prepare.py" --check
    if ($LASTEXITCODE -ne 0) {throw "Restore mismatch"}
}
Get-Content "$run/Render.log" | Select-String 'CUE |FAIL |Exception|DAWN COMPLETE|Error' | Select-Object -First 22
if ($result -ne 0 -or !(Select-String -Path "$run/Render.log" -Pattern 'DAWN COMPLETE' -Quiet)) {throw "Shoot failed"}
