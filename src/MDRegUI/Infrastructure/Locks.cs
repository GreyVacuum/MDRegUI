using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MDRegUI.Config;

namespace MDRegUI.Infrastructure
{
    /// <summary>
    /// 沿用上游 Locks 语义：RA2MO_INI → 本项目的 GameConfigIni 共享锁；
    /// CnCDDrawDeployment 保护渲染器部署文件；GetSharedFileLock 同上游。
    /// </summary>
    public static class Locks
    {
        public static readonly object GameConfigIni = new object();
        public static readonly object CnCDDrawDeployment = new object();

        private static readonly List<string> CnCDDrawDeploymentFileNames = new List<string>
        {
            "ddraw.dll",
            "ddraw.ini",
            AppConfig.Current.CnCDDrawDllName,
            AppConfig.Current.CnCDDrawIniName,
        };

        public static object GetSharedFileLock(string file)
        {
            string fileName = Path.GetFileName(file);

            if (CnCDDrawDeploymentFileNames.Contains(fileName, StringComparer.OrdinalIgnoreCase))
            {
                return CnCDDrawDeployment;
            }

            if (string.Equals(fileName, AppConfig.Current.GameConfigIniName, StringComparison.OrdinalIgnoreCase))
            {
                return GameConfigIni;
            }

            return null;
        }
    }
}
