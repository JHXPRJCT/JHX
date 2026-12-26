using System;
using System.Runtime.InteropServices;
using System.Linq;
using System.Management;
partial class JHX {
 long? adapterLuid;
 long ram,vram; int threads=Environment.ProcessorCount;
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Desc{
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string name;
  public uint vendor,device,sub,rev;public UIntPtr dedicated,sys,shared;public long luid;public uint flags;
 }
 [DllImport("dxgi.dll",ExactSpelling=true)]
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 static extern int CreateDXGIFactory1(ref Guid id,out IntPtr factory);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int EnumAdapter(IntPtr f,uint i,out IntPtr a);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int GetDesc(IntPtr a,out Desc d);
 static TFn Method<TFn>(IntPtr obj,int index) where TFn:class=>
  Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj),index*IntPtr.Size),typeof(TFn)) as TFn;
 [StructLayout(LayoutKind.Sequential)] struct Mem {public uint len,load;public ulong total,avail,page,pageFree,virt,virtFree,other;}
 [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx(ref Mem m);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]
 delegate int PreferredAdapter(IntPtr factory,uint index,uint preference,ref Guid iid,out IntPtr adapter);
 // Only probe on hybrid systems. The engine asks DXGI for high-performance
 // hardware, then checks D3D12 capability. Do not select by capacity alone.
 static bool SupportsEngine(IntPtr adapter){
  IntPtr dev=IntPtr.Zero,modern=IntPtr.Zero;
  try{
   var id=new Guid("189819f1-1db6-4b57-be54-1821339b85f7");
   if(D3D12CreateDevice(adapter,0xc000,ref id,out dev)<0||dev==IntPtr.Zero)return false;
   var data=new FeatureData();
   if(Method<QueryFeature>(dev,13)(dev,41,ref data,12)<0||data.second==0)return false;
   var device10=new Guid("517f8718-aa66-49f9-b02b-a7ab89c06031");
   return Marshal.QueryInterface(dev,ref device10,out modern)>=0&&modern!=IntPtr.Zero;
  }finally{if(modern!=IntPtr.Zero)Marshal.Release(modern);if(dev!=IntPtr.Zero)Marshal.Release(dev);}
 }
 static bool HardwareAdapter(Desc d)=>(d.flags&2)==0;
 static Desc? PreferredHardware(IntPtr factory){
  IntPtr f6=IntPtr.Zero;
  try{
   var factoryId=new Guid("c1b6694f-ff09-44a9-b03c-77900a0a1d17");
   if(Marshal.QueryInterface(factory,ref factoryId,out f6)<0||f6==IntPtr.Zero)return null;
   var next=Method<PreferredAdapter>(f6,29);
   var iid=new Guid("29038f61-3839-4626-91fd-086879011a05");
   for(uint i=0;i<32;i++){
    IntPtr a=IntPtr.Zero;
    if(next(f6,i,2,ref iid,out a)<0||a==IntPtr.Zero)break;
    try{
     if(Method<GetDesc>(a,10)(a,out var info)==0&&HardwareAdapter(info)&&SupportsEngine(a))return info;
    }finally{Marshal.Release(a);}
   }
  }finally{if(f6!=IntPtr.Zero)Marshal.Release(f6);}
  return null;
 }
 void Detect(){
  gpu="DirectX 12";adapterLuid=null;vram=0;
  var mem=new Mem{len=(uint)Marshal.SizeOf(typeof(Mem))};if(GlobalMemoryStatusEx(ref mem))ram=(long)Math.Round(mem.total/1073741824d);
  IntPtr fac=IntPtr.Zero;
  try{
   Guid id=new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
   if(CreateDXGIFactory1(ref id,out fac)!=0)return;
   var next=Method<EnumAdapter>(fac,12);
   int devices=0;
   for(uint i=0;i<32;i++){
    IntPtr a;if(next(fac,i,out a)!=0)break;
    try{Desc d;if(Method<GetDesc>(a,10)(a,out d)==0&&HardwareAdapter(d)){
     devices++;
     long mb=(long)(d.dedicated.ToUInt64()/1048576);
     if(mb>vram||gpu=="DirectX 12"){gpu=d.name;vram=mb;adapterLuid=d.luid;}
    }}finally{Marshal.Release(a);}
   }
   if(devices>1&&PreferredHardware(fac) is Desc chosen){
    gpu=chosen.name;adapterLuid=chosen.luid;vram=(long)(chosen.dedicated.ToUInt64()/1048576);
   }
  }catch{}finally{if(fac!=IntPtr.Zero)Marshal.Release(fac);}
 }
 string Hardware=>gpu+"   /   "+(vram>0?Math.Round(vram/1024.0,1)+" GB VRAM":"VRAM ?")+"   /   "+(ram>0?ram+" GB RAM":"RAM ?")+"   /   "+threads+T(" iş parçacığı"," threads");
 static int Tier(long mb,long gb,int cpu){
  if(mb<5500||gb<14||cpu<8)return 0;
  if(mb<7600||gb<20||cpu<12)return 1;
  if(mb<11500||gb<30||cpu<16)return 2;
  return mb>=15500&&cpu>=20?4:3;
 }
 bool FourGB=>vram>=3500&&vram<4608;
 bool ClearProfile=>slot==6||((slot==5||slot==7)&&FourGB);
 bool MeshRisk=>System.Text.RegularExpressions.Regex.IsMatch(gpu,@"\b(RX\s*5[567]\d{2}|GTX\s*1[06]\d{2})",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
 void MobilePreset(){
  if(FourGB)ClearWorld();
  else {
   Recommend();
   v["RESOLUTION"]="1664x936";v["console"]="series-s";
   v["UPSCALER_SCALE"]="native";v["scaling_mode"]="1/1";v["SHARPENING"]=InitialSharpness;
   v["TEXTURE_DETAIL"]="default";v["motion_blur"]="off";
  }
  v["balance"]="1";v["JHX_DYNAMIC"]="1";v["FRAME_RATE"]="60";
  v["REFLEX"]=gpu.ToUpperInvariant().Contains("RTX")?"on":"off";
  v["frame_generation"]="off";v["frame_generator"]="default";v["MFG_UNLOCKER"]="0";
 }

 void ClearWorld(){
  v["console"]="series-s";v["RESOLUTION"]="1664x936";v["FRAME_RATE"]="30";
  v["UPSCALER"]=gpu.ToUpperInvariant().Contains("RTX")?"dlss":"fsr";
  v["UPSCALER_SCALE"]="native";v["scaling_mode"]="1/1";v["SHARPENING"]=InitialSharpness;
  v["TEXTURE_DETAIL"]="default";v["motion_blur"]="off";
  v["budget"]="2000";v["balance"]="1";v["PRELOAD_THREADS"]="low";
  v["REFLEX"]=gpu.ToUpperInvariant().Contains("NVIDIA")?"on":"off";
  foreach(string k in new[]{"ped_max_texture_quality","ped_prop_max_texture_quality","hair_gpu_memory_budget","hair_simulation_quality","mirror_quality","reflection_quality","volumetrics_quality","local_shadow_quality","directional_shadow_quality"})v[k]="low";
  v["vehicle_max_texture_quality"]="medium";v["vehicle_hd_count"]="2";
  v["frame_generation"]="off";v["frame_generator"]="fsr";v["MFG_UNLOCKER"]="0";
 }
 void Recommend(){
  int n=Tier(vram,ram,threads);
  v["UPSCALER"]=gpu.ToUpperInvariant().Contains("RTX")?"dlss":"fsr";
  v["RESOLUTION"]=new[]{"1280x720","1664x936","1664x936","1920x1080","2560x1440"}[n];
  v["budget"]=new[]{"2000","3000","3500","default","default"}[n];
  // Pick memory limits by adapter, separately from the CPU-based visual preset.
  if(vram>=5000){
   v["balance"]="1";
   v["budget"]=vram<7000?"2500":vram<9300?"3500":vram<11300?"4000":"default";
  }
  v["console"]=n==4?"series-x":"series-s";
  v["lod_scale"]=n==0?"0.5":n<=2?"0.75":"1";
  v["grass_lod"]=n==0?"0.25":n<=2?"0.5":"1";
  v["TEXTURE_DETAIL"]=n==0?"2 levels down":n==1?"1 level down":"default";
  foreach(var k in options.Where(a=>a[1]==quality).Select(a=>a[0]).Where(k=>k!="texture_quality"&&k!="water_quality"))
   v[k]=n<=1?"low":n==2?"medium":"high";
  v["REFLEX"]=gpu.ToUpperInvariant().Contains("NVIDIA")?"boost":"off";
 }
}


