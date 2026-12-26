using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;

using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.XamlTypeInfo;

sealed partial class PanelApp : Application, IXamlMetadataProvider {
    // This code-only app has no App.xaml compiler-generated type provider.
    IXamlMetadataProvider? metadata;
    IXamlMetadataProvider Controls=>metadata??=new XamlControlsXamlMetaDataProvider();
    public IXamlType GetXamlType(Type type)=>Controls.GetXamlType(type);
    public IXamlType GetXamlType(string name)=>Controls.GetXamlType(name);
    public XmlnsDefinition[] GetXmlnsDefinitions()=>Controls.GetXmlnsDefinitions();
    static volatile PanelApp? app;
    readonly DispatcherQueue activationQueue=DispatcherQueue.GetForCurrentThread();
    static void Trace(string text){
        if(Environment.GetEnvironmentVariable("HOSHILINK_UI_TEST")=="1")
            File.AppendAllText(Path.Combine(AppContext.BaseDirectory,"activation.log"),text+Environment.NewLine);
    }
    [STAThread]
    static void Main() {
        using var activate=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\"+Wire.Name+".show",out bool first);
        if(!first){activate.Set();return;}
        var cancel=new CancellationTokenSource();
        var receiver=Task.Run(()=>{
            while(WaitHandle.WaitAny([activate,cancel.Token.WaitHandle])==0){
                var ui=app;
                if(ui!=null)ui.activationQueue.TryEnqueue(ui.Restore);
            }
        });
        Trace("Main");
        AppDomain.CurrentDomain.UnhandledException+=(_,e)=>Trace(e.ExceptionObject.ToString()??"Unhandled");
        WinRT.ComWrappersSupport.InitializeComWrappers();
        Desktop.PrepareLanguages();
        Application.Start(_=>{
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            Trace("Dispatcher");
            app=new PanelApp();
            app.UnhandledException+=(_,e)=>Trace(e.Exception.ToString());
            Trace("Application");
        });
        cancel.Cancel();receiver.Wait();cancel.Dispose();
    }
}
