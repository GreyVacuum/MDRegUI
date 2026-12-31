using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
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
        private int waitCount;
        private int startedWorkers;
        private List<BackgroundWorker> workers;
        public event EventHandler<TaskMessageEventArgs> ReportMessage;   // sender = ITask
        public event EventHandler<TaskCompletedEventArgs> TaskCompleted;

        public int WaitCount { get { return Thread.VolatileRead(ref this.waitCount); } }

        public TaskManager(List<TaskInstance> tasks) { this.tasks = tasks.ToList(); }

        public void RunAsync(TaskContext ctx)
        {
            if (this.WaitCount != 0) { throw new Exception("Existing tasks are running."); }

            this.workers = new List<BackgroundWorker>();
            foreach (var task in this.tasks)
            {
                var captured = task;
                var worker = new BackgroundWorker { WorkerReportsProgress = true };
                this.workers.Add(worker);

                EventHandler<TaskMessageEventArgs> forwarder = null;
                forwarder = (object ts, TaskMessageEventArgs te) =>
                {
                    worker.ReportProgress(0, te);
                };

                worker.DoWork += (object sender, DoWorkEventArgs e) =>
                {
                    // 与上游一致：任务线程固定 InvariantCulture（异常消息走英文基准）
                    Thread.CurrentThread.CurrentUICulture = CultureInfo.InvariantCulture;
                    Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
                    captured.Task.ReportMessage += forwarder;
                    try
                    {
                        // 与上游 RELEASE 一致：不在此处吞异常。让异常冒泡到 BackgroundWorker，
                        // 由 RunWorkerCompleted 的 e.Error 统一报一条失败消息；否则 e.Error 为 null，
                        // 会额外误报"执行完成"，与"执行失败"自相矛盾、误导使用者。
                        captured.Task.DoWork(ctx);
                    }
                    finally
                    {
                        captured.Task.ReportMessage -= forwarder;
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
                    Interlocked.Decrement(ref this.waitCount);
                    try
                    {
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
                    }
                    finally
                    {
                        // 状态收尾不受消息 handler 异常影响，避免 WaitCount 归零但 CompleteRun 永不触发。
                        var done = this.TaskCompleted;
                        if (done != null) { done(this, new TaskCompletedEventArgs { TaskInstance = captured }); }
                    }
                };
            }

            foreach (var worker in this.workers)
            {
                try
                {
                    Interlocked.Increment(ref this.waitCount);
                    worker.RunWorkerAsync();
                    Interlocked.Increment(ref this.startedWorkers);
                }
                catch (Exception ex)
                {
                    Interlocked.Decrement(ref this.waitCount);
                    var handler = this.ReportMessage;
                    if (handler != null)
                    {
                        handler(null, new TaskMessageEventArgs
                        {
                            Level = MessageLevel.Critical,
                            Text = Strings.F("TaskManager_ExecutionFailed", ex.Message),
                        });
                    }
                }
            }

            // 只有当没有任何 worker 成功启动时才需要尾部兜底收尾。
            // 若有 worker 已成功启动并极速完成（WaitCount 归零），完成事件已由该 worker 触发过；
            // 此处再触发会让 CompleteRun 执行两次（重复"完成"消息、重复日志落盘与保留策略）。
            if (this.startedWorkers == 0)
            {
                var done = this.TaskCompleted;
                if (done != null) { done(this, new TaskCompletedEventArgs { TaskInstance = null }); }
            }
        }
    }
}
