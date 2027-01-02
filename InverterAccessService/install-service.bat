@echo off
setlocal

:: ==========================================
:: Configuration - Update these values
:: ==========================================
set "SERVICE_NAME=TaranisService"
set "DISPLAY_NAME=taranis Inverter Control Service"
set "DESCRIPTION=Controls a Deye Inverter with Amber Electric Electricity Provider."
set "BIN_PATH=C:\Program Files (x86)\Mackay-Fisher\Taranis\InverterAccessService.exe"
set "START_TYPE=auto"

:: Log On As Account Settings
:: Examples: "LocalSystem", "NT AUTHORITY\LocalService", "NT AUTHORITY\NetworkService", ".\LocalUser", or "DOMAIN\DomainUser"
set "SERVICE_ACCOUNT=.\??????"
set "SERVICE_PASSWORD=???????"

:: ==========================================
:: Check for Administrator privileges
:: ==========================================
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo [ERROR] This script must be run as Administrator.
    pause
    exit /b 1
)

:: ==========================================
:: Register, configure, and start the service
:: ==========================================
echo Creating service "%SERVICE_NAME%"...

:: If using LocalSystem, no password is needed
if /i "%SERVICE_ACCOUNT%"=="LocalSystem" (
    sc.exe create "%SERVICE_NAME%" binPath= "%BIN_PATH%" start= %START_TYPE% DisplayName= "%DISPLAY_NAME%" obj= "LocalSystem"
) else (
    sc.exe create "%SERVICE_NAME%" binPath= "%BIN_PATH%" start= %START_TYPE% DisplayName= "%DISPLAY_NAME%" obj= "%SERVICE_ACCOUNT%" password= "%SERVICE_PASSWORD%"
)

if %errorlevel% neq 0 (
    echo [ERROR] Failed to create service.
    pause
    exit /b 1
)

echo Setting service description...
sc.exe description "%SERVICE_NAME%" "%DESCRIPTION%"

echo Starting service...
sc.exe start "%SERVICE_NAME%"

echo.
echo Done!
pause
endlocal

