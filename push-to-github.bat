@echo off
chcp 65001 >nul
title MDRegUI - Push to GitHub
echo ============================================
echo   MDRegUI - Push to GitHub
echo ============================================
echo.

rem 定位项目根目录：脚本所在目录即项目根（与 MDRegUI.sln 同级）
set "REPO=%~dp0"
cd /d "%REPO%"
if not exist "MDRegUI.sln" (
    echo [ERROR] 找不到 MDRegUI.sln。
    echo 请把本脚本放到解压后的项目根目录（与 MDRegUI.sln 同一层）再运行。
    echo.
    pause
    exit /b 1
)

echo [1/4] 初始化本地 git 仓库（若已存在会复用）...
if not exist ".git" git init
if errorlevel 1 goto fail

echo [2/4] 暂存全部文件...
git add -A
if errorlevel 1 goto fail

echo [3/4] 创建提交...
git -c user.name="GreyVacuum" -c user.email="greyvacuum@users.noreply.github.com" commit -m "feat: MDRegUI v1.0.0 initial release - GPLv3 registration tool for RA2 Yuri's Revenge mods" 2>nul
if not errorlevel 1 goto commit_ok
echo   （没有新变更或已有相同提交，继续...）

:commit_ok
echo [4/4] 推送到 GitHub（可能会弹出浏览器让你登录 GitHub）...
rem 幂等设置 remote：已存在则改 URL，不存在才添加，避免先删后建丢失其他本地配置
git remote get-url origin >nul 2>&1
if errorlevel 1 (
    git remote add origin https://github.com/GreyVacuum/MDRegUI.git
) else (
    git remote set-url origin https://github.com/GreyVacuum/MDRegUI.git
)
if errorlevel 1 goto fail
git branch -M main
rem 不用 -f：普通推送；若远端有本地未包含的提交会安全拒绝，由用户手动合并后再推
git push -u origin main
if errorlevel 1 goto fail

echo.
echo [OK] 推送成功！打开 https://github.com/GreyVacuum/MDRegUI 查看。
echo.
pause
exit /b 0

:fail
echo.
echo [FAILED] 推送失败。常见原因：
echo   1. Git 未安装，或 Git Credential Manager 未登录 GitHub
echo   2. 浏览器登录的账号不是 GreyVacuum，或该账号无权写入此仓库
echo.
echo 备选：用网页上传，打开 https://github.com/GreyVacuum/MDRegUI
echo       点 "Add file" -^> "Upload files"，把项目文件拖进去。
echo.
pause
exit /b 1
