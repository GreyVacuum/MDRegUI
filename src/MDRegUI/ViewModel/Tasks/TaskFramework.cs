using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Threading;
using MDRegUI.Backup;
using MDRegUI.Localization;

namespace MDRegUI.ViewModel.Tasks
{
    public enum MessageLevel { Info, Warning, Error, Critical }

    public sealed class TaskMessageEventArgs : EventArgs
    {
        public MessageLevel Level;
        public string Text;
    }

    /// <summary>任务执行上下文：游戏目录 + 备份引擎。</summary>
    public sealed class TaskContext
    {
        public string GameDir;
        public BackupStore Backup;
    }

    public interface ITask
    {
        string TaskId { get; }
        string DescriptionKey { get; }   // 日志分组名（本地化键）
        event EventHandler<TaskMessageEventArgs> ReportMessage;
        void DoWork(TaskContext ctx);
    }

    public static class TaskReporter
    {
        public static void Info(ITask task, string text)
        {
            ((TaskBase)task).Raise(MessageLevel.Info, text);
        }
        public static void Warn(ITask task, string text)
        {
            ((TaskBase)task).Raise(MessageLevel.Warning, text);
        }
        public static void Error(ITask task, string text)
        {
            ((TaskBase)task).Raise(MessageLevel.Error, text);
        }
    }

    /// <summary>任务侧调用约定：this.Info(...) / this.Warn(...) / this.Error(...)。</summary>
    public static class TaskReporterExtensions
    {
        public static void Info(this ITask task, string text) { TaskReporter.Info(task, text); }
        public static void Warn(this ITask task, string text) { TaskReporter.Warn(task, text); }
        public static void Error(this ITask task, string text) { TaskReporter.Error(task, text); }
    }

    /// <summary>
    /// 所有任务的公共基类：TaskId / DescriptionKey / ReportMessage 事件及触发方法。
    /// （接口事件无法在外部触发，故集中在基类实现 Raise。）
    /// </summary>
    public abstract class TaskBase : ITask
    {
        public abstract string TaskId { get; }
        public abstract string DescriptionKey { get; }

        public event EventHandler<TaskMessageEventArgs> ReportMessage;

        /// <summary>触发一条任务消息（sender = 本任务）。</summary>
        public void Raise(MessageLevel level, string text)
        {
            var handler = this.ReportMessage;
            if (handler != null) { handler(this, new TaskMessageEventArgs { Level = level, Text = text }); }
        }

        public abstract void DoWork(TaskContext ctx);
    }

    /// <summary>任务失败时携带本地化描述文本（与上游 LocalizedException 语义一致）。</summary>
    public sealed class LocalizedException : Exception
    {
        public string LocalizedText;
        public LocalizedException(string message) : base(message) { this.LocalizedText = message; }
    }

    public sealed class TaskInstance
    {
        public ITask Task;
    }

    public sealed class TaskCompletedEventArgs : EventArgs
    {
        public TaskInstance TaskInstance;
    }

    /// <summary>
    /// 与上游 TaskManager 一致：每个任务一个 BackgroundWorker 并行执行，
    /// 消息经 ProgressChanged 汇聚；WaitCount 表示剩余任务数。
    /// </summary>
    public class TaskManager
    {
        private readonly List<TaskInstance> tasks;
        public int WaitCount { get; private set; }
        private List<BackgroundWorker> workers;
        public event EventHandler<TaskMessageEventArgs> ReportMessage;   // sender = ITask
        public event EventHandler<TaskCompletedEventArgs> TaskCompleted;

        public TaskManager(List<TaskInstance> tasks) { this.tasks = tasks; }

        public void RunAsync(TaskContext ctx)
        {
            if (this.WaitCount != 0) { throw new Exception("Existing tasks are running."); }

            this.workers = new List<BackgroundWorker>();
            foreach (var task in this.tasks)
            {
                var captured = task;
                var worker = new BackgroundWorker { WorkerReportsProgress = true };
                this.workers.Add(worker);
                this.WaitCount++;

                worker.DoWork += (object sender, DoWorkEventArgs e) =>
                {
                    // 与上游一致：任务线程固定 InvariantCulture（异常消息走英文基准）
                    Thread.CurrentThread.CurrentUICulture = CultureInfo.InvariantCulture;
                    Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
                    captured.Task.ReportMessage += (object ts, TaskMessageEventArgs te) =>
                    {
                        worker.ReportProgress(0, te);
                    };
                    try
                    {
                        captured.Task.DoWork(ctx);
                    }
                    catch (Exception ex)
                    {
                        string text = ex is LocalizedException ? ((LocalizedException)ex).LocalizedText : ex.Message;
                        worker.ReportProgress(0, new TaskMessageEventArgs
                        {
                            Level = MessageLevel.Critical,
                            Text = Strings.F("TaskManager_ExecutionFailed", text),
                        });
                    }
                };

                worker.ProgressChanged += (object sender, ProgressChangedEventArgs e) =>
                {
                    var msg = (TaskMessageEventArgs)e.UserState;
                    var handler = this.ReportMessage;
                    if (handler != null) { handler(captured.Task, msg); }
                };

                worker.RunWorkerCompleted += (object sender, RunWorkerCompletedEventArgs e) =>
                {
                    this.WaitCount--;
                    if (e.Error != null)
                    {
                        string text = e.Error is LocalizedException ? ((LocalizedException)e.Error).LocalizedText : e.Error.Message;
                        var handler = this.ReportMessage;
                        if (handler != null)
                        {
                            handler(captured.Task, new TaskMessageEventArgs
                            {
                                Level = MessageLevel.Critical,
                                Text = Strings.F("TaskManager_ExecutionFailed", text),
                            });
                        }
                    }
                    else
                    {
                        var handler = this.ReportMessage;
                        if (handler != null)
                        {
                            handler(captured.Task, new TaskMessageEventArgs
                            {
                                Level = MessageLevel.Info,
                                Text = Strings.T("TaskManager_ExecutionComplete"),
                            });
                        }
                    }
                    var done = this.TaskCompleted;
                    if (done != null) { done(this, new TaskCompletedEventArgs { TaskInstance = captured }); }
                };
            }
            foreach (var worker in this.workers) { worker.RunWorkerAsync(); }
        }
    }
}
