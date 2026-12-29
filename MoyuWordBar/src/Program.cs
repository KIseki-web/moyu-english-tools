using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;

namespace MoyuWordBar
{
    public static class Program
    {
        private const string MutexName = "Global\\MoyuWordBar_SingleInstance_Mutex";
        private const string ShowEventName = "Global\\MoyuWordBar_Show_Event";

        [STAThread]
        public static void Main(string[] args)
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    try
                    {
                        using (EventWaitHandle ev = EventWaitHandle.OpenExisting(ShowEventName))
                        {
                            ev.Set();
                        }
                    }
                    catch
                    {
                    }
                    return;
                }

                EventWaitHandle showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);

                try
                {
                    AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
                    {
                        Storage.LogError("UnhandledException", e.ExceptionObject as Exception);
                    };

                    Application app = new Application();
                    app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

                    app.DispatcherUnhandledException += delegate(object s, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
                    {
                        Storage.LogError("DispatcherUnhandledException", e.Exception);
                        e.Handled = true;
                    };

                    AppSettings settings = Storage.LoadSettings();
                    AppState state = Storage.LoadState();
                    List<WordEntry> words = Storage.LoadAllWords();

                    if (words.Count == 0)
                    {
                        MessageBox.Show("未能加载词库文件，请检查 data\\words.tsv。", "摸鱼背单词", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    WordScheduler scheduler = new WordScheduler(words, state, settings);
                    MainBarWindow bar = new MainBarWindow(settings, scheduler);

                    // Background listener so launching exe again wakes the hidden bar cleanly
                    Thread listener = new Thread(delegate()
                    {
                        while (true)
                        {
                            try
                            {
                                showEvent.WaitOne();
                                bar.Dispatcher.BeginInvoke(new Action(delegate
                                {
                                    bar.ShowBar();
                                }));
                            }
                            catch
                            {
                                break;
                            }
                        }
                    });
                    listener.IsBackground = true;
                    listener.Start();

                    bar.Show();
                    app.Run(bar);
                }
                catch (Exception ex)
                {
                    Storage.LogError("Main", ex);
                    MessageBox.Show("启动失败：" + ex.Message, "摸鱼背单词", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    try { showEvent.Close(); } catch { }
                }
            }
        }
    }
}
