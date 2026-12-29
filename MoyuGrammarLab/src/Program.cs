using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;

namespace MoyuGrammarLab
{
    public static class Program
    {
        private const string MutexName = "Global\\MoyuGrammarLab_SingleInstance_Mutex";

        [STAThread]
        public static void Main(string[] args)
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("「语法与拼写实验室」已在运行中，请在任务栏切换查看。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                try
                {
                    AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
                    {
                        Storage.LogError("UnhandledException", e.ExceptionObject as Exception);
                    };

                    Application app = new Application();
                    app.DispatcherUnhandledException += delegate(object s, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
                    {
                        Storage.LogError("DispatcherUnhandledException", e.Exception);
                        e.Handled = true;
                    };

                    List<GrammarLesson> lessons = Storage.LoadLessons();
                    List<WordEntry> words = Storage.LoadWords();
                    StudioData data = Storage.LoadStudioData();

                    if (lessons.Count == 0)
                    {
                        MessageBox.Show("未能加载语法课程数据，请检查 data\\grammar_lessons.json。", "启动失败", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    MainWindow win = new MainWindow(lessons, words, data);
                    app.Run(win);
                }
                catch (Exception ex)
                {
                    Storage.LogError("Main", ex);
                    MessageBox.Show("启动失败：" + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
