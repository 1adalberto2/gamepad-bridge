namespace GamepadBridge.Core;

public sealed record OutputModel(string Id, string Name, string UsbId, string[] Slots)
{
    public static readonly OutputModel Xbox = new("xbox-360-wired","Xbox 360","045E:028E",
        ["A","B","X","Y","LB","RB","Voltar","Iniciar","L3","R3","LT","RT"]);
    public static readonly OutputModel DS3 = Sony("dualshock-3","DualShock 3","054C:0268","Select","Start");
    public static readonly OutputModel DS4 = Sony("dualshock-4-v2","DualShock 4","054C:09CC","Share");
    public static readonly OutputModel DS5 = Sony("dualsense","DualSense","054C:0CE6","Create");
    private static OutputModel Sony(string id,string name,string usb,string share,string start="Options") => new(id,name,usb,
        ["× Cruz","○ Círculo","□ Quadrado","△ Triângulo","L1","R1",share,start,"L3","R3","L2","R2"]);
    public static readonly OutputModel[] All=[Xbox,DS3,DS4,DS5];
    public static OutputModel Find(string? id) => Array.Find(All,m=>m.Id==id) ?? Xbox;
    public override string ToString() => Name;
}
