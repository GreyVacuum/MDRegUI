using System;
using System.Collections.Generic;
using MDRegUI.Localization;

namespace MDRegUI.ViewModel.Tasks
{
    public enum TaskGroup { Diagnostics, Registry, File }

    public sealed class TaskDefinition
    {
        public string Id;             // 与 MDRegUI.cfg [Tasks] 键一致
        public string DescriptionKey; // 显示名键
        public TaskGroup Group;
        public bool Modifies;         // true=修改类（需确认弹窗 + 徽标）
        public string ModifyBadgeKey; // "BadgeRegistry" / "BadgeFile" / null
        public Func<ITask> Create;    // 工厂
    }

    /// <summary>23 项任务目录：顺序即 UI 与日志顺序；默认值来自 MDRegUI.cfg [Tasks]。</summary>
    public static class TaskCatalog
    {
        public static readonly List<TaskDefinition> All = new List<TaskDefinition>
        {
            // ---- 系统诊断（只读）----
            new TaskDefinition { Id="BasicInfo",            DescriptionKey="Task_BasicInfo",            Group=TaskGroup.Diagnostics, Modifies=false, Create=() => new BasicInfoTask() },
            new TaskDefinition { Id="RuntimeComponent",     DescriptionKey="Task_RuntimeComponent",     Group=TaskGroup.Diagnostics, Modifies=false, Create=() => new RuntimeComponentTask() },
            new TaskDefinition { Id="EncodingCheck",        DescriptionKey="Task_EncodingCheck",        Group=TaskGroup.Diagnostics, Modifies=false, Create=() => new EncodingCheckTask() },
            new TaskDefinition { Id="PathCheck",            DescriptionKey="Task_PathCheck",            Group=TaskGroup.Diagnostics, Modifies=true,  ModifyBadgeKey="BadgeRegistry", Create=() => new PathCheckTask() },
            new TaskDefinition { Id="QRes",                 DescriptionKey="Task_QRes",                 Group=TaskGroup.Diagnostics, Modifies=false, Create=() => new QResTask() },
            new TaskDefinition { Id="FalsePositive",        DescriptionKey="Task_FalsePositive",        Group=TaskGroup.Diagnostics, Modifies=false, Create=() => new FalsePositiveTask() },
            new TaskDefinition { Id="InfectedExeCheck",     DescriptionKey="Task_InfectedExeCheck",     Group=TaskGroup.Diagnostics, Modifies=false, Create=() => new InfectedExeCheckTask() },
            new TaskDefinition { Id="DisinfectParite",      DescriptionKey="Task_DisinfectParite",      Group=TaskGroup.Diagnostics, Modifies=true,  ModifyBadgeKey="BadgeFile", Create=() => new DisinfectPariteTask() },
            new TaskDefinition { Id="SpeakerNum",           DescriptionKey="Task_SpeakerNum",           Group=TaskGroup.Diagnostics, Modifies=false, Create=() => new SpeakerNumTask() },
            new TaskDefinition { Id="NetworkInterface",     DescriptionKey="Task_NetworkInterface",     Group=TaskGroup.Diagnostics, Modifies=false, Create=() => new NetworkInterfaceTask() },
            new TaskDefinition { Id="DirectXRuntime",       DescriptionKey="Task_DirectXRuntime",       Group=TaskGroup.Diagnostics, Modifies=false, Create=() => new DirectXRuntimeTask() },

            // ---- 注册表与系统（修改类）----
            new TaskDefinition { Id="Ra2Reg",               DescriptionKey="Task_Ra2Reg",               Group=TaskGroup.Registry,    Modifies=true, ModifyBadgeKey="BadgeRegistry", Create=() => new Ra2RegTask() },
            new TaskDefinition { Id="CompatibilitySetting", DescriptionKey="Task_CompatibilitySetting", Group=TaskGroup.Registry,    Modifies=true, ModifyBadgeKey="BadgeRegistry", Create=() => new CompatibilitySettingTask() },
            new TaskDefinition { Id="ForegroundLockTimeout",DescriptionKey="Task_ForegroundLockTimeout",Group=TaskGroup.Registry,    Modifies=true, ModifyBadgeKey="BadgeRegistry", Create=() => new ForegroundLockTimeoutTask() },
            new TaskDefinition { Id="DDrawDLL",             DescriptionKey="Task_DDrawDLL",             Group=TaskGroup.Registry,    Modifies=true, ModifyBadgeKey="BadgeRegistry", Create=() => new DDrawDLLTask() },
            new TaskDefinition { Id="ProcessMitigation",    DescriptionKey="Task_ProcessMitigation",    Group=TaskGroup.Registry,    Modifies=true, ModifyBadgeKey="BadgeRegistry", Create=() => new ProcessMitigationTask() },
            new TaskDefinition { Id="FirewallSetting",      DescriptionKey="Task_FirewallSetting",      Group=TaskGroup.Registry,    Modifies=true, ModifyBadgeKey="BadgeRegistry", Create=() => new FirewallSettingTask() },
            new TaskDefinition { Id="DefenderExclusion",    DescriptionKey="Task_DefenderExclusion",    Group=TaskGroup.Registry,    Modifies=true, ModifyBadgeKey="BadgeRegistry", Create=() => new DefenderExclusionTask() },
            new TaskDefinition { Id="XboxGameBar",          DescriptionKey="Task_XboxGameBar",          Group=TaskGroup.Registry,    Modifies=false, Create=() => new XboxGameBarTask() },

            // ---- 游戏文件与配置（修改类）----
            new TaskDefinition { Id="UserName",             DescriptionKey="Task_UserName",             Group=TaskGroup.File,        Modifies=true, ModifyBadgeKey="BadgeFile", Create=() => new UserNameTask() },
            new TaskDefinition { Id="Resolution",           DescriptionKey="Task_Resolution",           Group=TaskGroup.File,        Modifies=true, ModifyBadgeKey="BadgeFile", Create=() => new ResolutionTask() },
            new TaskDefinition { Id="Renderer",             DescriptionKey="Task_Renderer",             Group=TaskGroup.File,        Modifies=true, ModifyBadgeKey="BadgeFile", Create=() => new RendererTask() },
            new TaskDefinition { Id="ClientVolume",         DescriptionKey="Task_ClientVolume",         Group=TaskGroup.File,        Modifies=true, ModifyBadgeKey="BadgeFile", Create=() => new ClientVolumeTask() },
            new TaskDefinition { Id="RemoveObsoleteFiles",  DescriptionKey="Task_RemoveObsoleteFiles",  Group=TaskGroup.File,        Modifies=true, ModifyBadgeKey="BadgeFile", Create=() => new RemoveObsoleteFilesTask() },
            new TaskDefinition { Id="RemoveZoneIdentifier", DescriptionKey="Task_RemoveZoneIdentifier", Group=TaskGroup.File,        Modifies=true, ModifyBadgeKey="BadgeFile", Create=() => new RemoveZoneIdentifierTask() },
        };

        public static string GroupHeaderKey(TaskGroup group)
        {
            switch (group)
            {
                case TaskGroup.Diagnostics: return "GroupDiagnostics";
                case TaskGroup.Registry: return "GroupRegistry";
                default: return "GroupFile";
            }
        }
    }
}
