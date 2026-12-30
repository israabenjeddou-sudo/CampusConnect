@echo off
setlocal
set "ASPNETCORE_ENVIRONMENT=Development"
set "ASPNETCORE_URLS=http://localhost:5189"
start "" /D "%~dp0publish" "%~dp0publish\CampusConnect.exe"
ping 127.0.0.1 -n 4 >nul
start "" "http://localhost:5189"
