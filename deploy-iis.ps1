param(
    [string]$SiteName = "RoomReserver",
    [int]$Port = 8080,
    [string]$PublishPath = "C:\inetpub\RoomReserver",
    [string]$SqlServer = ".\SQLEXPRESS"
)

$ErrorActionPreference = "Stop"

function Step($text) { Write-Host ""; Write-Host "==> $text" -ForegroundColor Cyan }
function Ok($text) { Write-Host "    $text" -ForegroundColor Green }
function Stop-With($text) {
    Write-Host ""
    Write-Host $text -ForegroundColor Yellow
    Write-Host ""
    Read-Host "Press Enter to close"
    exit 1
}

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole(
    [Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Start-Process powershell.exe -Verb RunAs -ArgumentList @(
        "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "`"$PSCommandPath`"",
        "-SiteName", $SiteName, "-Port", $Port, "-PublishPath", "`"$PublishPath`"", "-SqlServer", "`"$SqlServer`"")
    exit
}

$root = Split-Path -Parent $PSCommandPath
$project = Join-Path $root "RoomReserver\RoomReserver.csproj"
$migrations = Join-Path $root "RoomReserver\Migrations"

Write-Host "Room Reserver - deploy to IIS" -ForegroundColor White
Write-Host "Site: $SiteName   Port: $Port   Folder: $PublishPath   SQL: $SqlServer"

Step "Checking the project"
if (-not (Test-Path $project)) { Stop-With "Can't find $project. Keep this script in the solution folder (next to RoomReserver.sln)." }
if (-not (Test-Path $migrations)) { Stop-With "There are no migrations yet. In Visual Studio's Package Manager Console run: Add-Migration InitialCreate. Then run this again." }
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { Stop-With "The .NET SDK isn't installed. Install Visual Studio with the ASP.NET workload first." }
Ok "Project and migrations found."

Step "Turning on IIS (first run only, can take a few minutes)"
$features = @(
    "IIS-WebServerRole", "IIS-WebServer", "IIS-CommonHttpFeatures", "IIS-DefaultDocument",
    "IIS-StaticContent", "IIS-HttpErrors", "IIS-RequestFiltering", "IIS-ManagementConsole",
    "IIS-ManagementScriptingTools")
foreach ($feature in $features) {
    $state = (Get-WindowsOptionalFeature -Online -FeatureName $feature).State
    if ($state -ne "Enabled") {
        Enable-WindowsOptionalFeature -Online -FeatureName $feature -All -NoRestart | Out-Null
        Ok "Turned on $feature"
    }
}
Ok "IIS is on."

Step "Checking the ASP.NET Core Hosting Bundle"
$ancm = Join-Path $env:ProgramFiles "IIS\Asp.Net Core Module\V2\aspnetcorev2.dll"
if (-not (Test-Path $ancm)) {
    if (Get-Command winget -ErrorAction SilentlyContinue) {
        Ok "Installing it with winget..."
        winget install --id Microsoft.DotNet.HostingBundle.8 -e --accept-source-agreements --accept-package-agreements
        net stop was /y | Out-Null
        net start w3svc | Out-Null
    }
    if (-not (Test-Path $ancm)) {
        Stop-With "Install the '.NET 8 Hosting Bundle' from https://dotnet.microsoft.com/download/dotnet/8.0 (under ASP.NET Core Runtime, Windows, 'Hosting Bundle'), then run this again."
    }
}
Ok "Hosting Bundle installed."

Step "Checking SQL Server Express"
$sqlService = Get-Service -Name 'MSSQL$SQLEXPRESS' -ErrorAction SilentlyContinue
if (-not $sqlService -and $SqlServer -eq ".\SQLEXPRESS") {
    Stop-With "SQL Server Express isn't installed. Download 'SQL Server Express' from https://www.microsoft.com/sql-server/sql-server-downloads, choose Basic install, then run this again."
}
if ($sqlService -and $sqlService.Status -ne "Running") { Start-Service $sqlService.Name }
Ok "SQL Server is running."

Import-Module WebAdministration
Step "Publishing the app to $PublishPath"
if (Test-Path "IIS:\Sites\$SiteName") { Stop-Website -Name $SiteName -ErrorAction SilentlyContinue }
if (Test-Path "IIS:\AppPools\$SiteName") {
    if ((Get-WebAppPoolState -Name $SiteName).Value -ne "Stopped") { Stop-WebAppPool -Name $SiteName }
    Start-Sleep -Seconds 2
}
dotnet publish $project -c Release -o $PublishPath --nologo
if ($LASTEXITCODE -ne 0) { Stop-With "Publishing failed. Fix the build errors shown above, then run this again." }
Ok "Published."

Step "Writing appsettings.Production.json"
$connection = "Server=$SqlServer;Database=RoomReserver;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
$settings = @{ ConnectionStrings = @{ DefaultConnection = $connection } } | ConvertTo-Json -Depth 3
Set-Content -Path (Join-Path $PublishPath "appsettings.Production.json") -Value $settings -Encoding UTF8
Ok "Connection string set to $SqlServer."

Step "Setting up the IIS site"
if (-not (Test-Path "IIS:\AppPools\$SiteName")) { New-WebAppPool -Name $SiteName | Out-Null }
Set-ItemProperty "IIS:\AppPools\$SiteName" -Name managedRuntimeVersion -Value ""
Set-ItemProperty "IIS:\AppPools\$SiteName" -Name processModel.loadUserProfile -Value $true
if (Test-Path "IIS:\Sites\$SiteName") {
    Set-ItemProperty "IIS:\Sites\$SiteName" -Name physicalPath -Value $PublishPath
} else {
    New-Website -Name $SiteName -Port $Port -PhysicalPath $PublishPath -ApplicationPool $SiteName | Out-Null
}
Ok "Site '$SiteName' on port $Port, app pool '$SiteName' (No Managed Code)."

Step "Giving the app pool access to SQL Server"
$login = "IIS APPPOOL\$SiteName"
$sql = @"
IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'$login')
    CREATE LOGIN [$login] FROM WINDOWS;
ALTER SERVER ROLE dbcreator ADD MEMBER [$login];
IF DB_ID(N'RoomReserver') IS NOT NULL
BEGIN
    EXEC(N'USE [RoomReserver];
          IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N''$login'')
              CREATE USER [$login] FOR LOGIN [$login];
          ALTER ROLE db_owner ADD MEMBER [$login];');
END
"@
try {
    $conn = New-Object System.Data.SqlClient.SqlConnection "Server=$SqlServer;Database=master;Integrated Security=True;TrustServerCertificate=True"
    $conn.Open()
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = $sql
    $cmd.ExecuteNonQuery() | Out-Null
    $conn.Close()
    Ok "Login '$login' can create and use the RoomReserver database."
} catch {
    Stop-With "Couldn't set up the database login: $($_.Exception.Message)"
}

Step "Starting the site"
Start-WebAppPool -Name $SiteName
Start-Website -Name $SiteName
$url = "http://localhost:$Port"
Ok "Running at $url (the first load takes a few seconds while the database is created)."
Start-Process $url

Write-Host ""
Write-Host "Done. For the README's 'Where it was deployed' section:" -ForegroundColor White
Write-Host "  IIS on $env:COMPUTERNAME, site '$SiteName' at $url, database on SQL Server Express ($SqlServer)."
Write-Host ""
Read-Host "Press Enter to close"
