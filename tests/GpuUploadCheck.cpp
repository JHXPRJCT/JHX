#include <windows.h>
#include <wrl/client.h>
#include <d3d12.h>
#include <dxgi1_6.h>
#include <cstdio>
#include <vector>
#include <fstream>
#include <cstring>
using Microsoft::WRL::ComPtr;
#define OK(call) do {HRESULT hr=(call); if(FAILED(hr)){printf("line %d %lx\n",__LINE__,hr);return 1;}}while(0)
int main(){
 ComPtr<IDXGIFactory4> factory; OK(CreateDXGIFactory1(IID_PPV_ARGS(&factory)));
 ComPtr<IDXGIAdapter1> ad; OK(factory->EnumAdapters1(0,&ad));
 DXGI_ADAPTER_DESC1 desc{};ad->GetDesc1(&desc);
 if(desc.Flags&DXGI_ADAPTER_FLAG_SOFTWARE)return 2;
 printf("hardware %ls\n",desc.Description);
 ComPtr<ID3D12Device> dev; OK(D3D12CreateDevice(ad.Get(),D3D_FEATURE_LEVEL_12_0,IID_PPV_ARGS(&dev)));
 ComPtr<ID3D12CommandQueue> q;D3D12_COMMAND_QUEUE_DESC qd{}; OK(dev->CreateCommandQueue(&qd,IID_PPV_ARGS(&q)));
 ComPtr<ID3D12CommandAllocator> al;OK(dev->CreateCommandAllocator(D3D12_COMMAND_LIST_TYPE_DIRECT,IID_PPV_ARGS(&al)));
 ComPtr<ID3D12GraphicsCommandList> cl;OK(dev->CreateCommandList(0,D3D12_COMMAND_LIST_TYPE_DIRECT,al.Get(),nullptr,IID_PPV_ARGS(&cl)));
 const size_t bytes=128*4096,srcBytes=bytes*128;
 ComPtr<ID3D12Resource> b[3];
 for(int i=0;i<3;i++){
  D3D12_HEAP_PROPERTIES heap{};heap.Type=i?D3D12_HEAP_TYPE_READBACK:D3D12_HEAP_TYPE_UPLOAD;
  D3D12_RESOURCE_DESC d{};d.Dimension=D3D12_RESOURCE_DIMENSION_BUFFER;d.Width=i?bytes:srcBytes;d.Height=d.DepthOrArraySize=d.MipLevels=d.SampleDesc.Count=1;d.Layout=D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
  OK(dev->CreateCommittedResource(&heap,D3D12_HEAP_FLAG_NONE,&d,i?D3D12_RESOURCE_STATE_COPY_DEST:D3D12_RESOURCE_STATE_GENERIC_READ,nullptr,IID_PPV_ARGS(&b[i])));
 }
 std::vector<unsigned char> in(srcBytes),ref(bytes),seen(bytes);
 unsigned seed=13579;for(auto& x:in){seed=seed*1664525u+1013904223u;x=seed>>24;}
 void* v; OK(b[0]->Map(0,nullptr,&v));memcpy(v,in.data(),srcBytes);b[0]->Unmap(0,nullptr);
 std::ifstream file("list.txt");int mode,at,offset,n;long long total[2]={},count[2]={};
 while(file>>mode>>at>>offset>>n){
  if(mode<0||mode>1||at<0||offset<0||n<=0||at+n>bytes||offset+n>srcBytes)return 3;
  if(mode==0)memcpy(ref.data()+at,in.data()+offset,n);
  else for(int i=at;i<at+n;i++)if(seen[i]++)return 4;
  cl->CopyBufferRegion(b[1+mode].Get(),at,b[0].Get(),offset,n);
  total[mode]+=n;count[mode]++;
 }
 if(count[0]!=16384||total[1]!=bytes)return 5;
 OK(cl->Close());ID3D12CommandList* cmds[]={cl.Get()};q->ExecuteCommandLists(1,cmds);
 ComPtr<ID3D12Fence> f;OK(dev->CreateFence(0,D3D12_FENCE_FLAG_NONE,IID_PPV_ARGS(&f)));
 HANDLE event=CreateEventW(nullptr,FALSE,FALSE,nullptr);OK(q->Signal(f.Get(),1));OK(f->SetEventOnCompletion(1,event));
 if(WaitForSingleObject(event,15000)!=WAIT_OBJECT_0)return 6;CloseHandle(event);
 OK(dev->GetDeviceRemovedReason());
 for(int i=0;i<2;i++){OK(b[i+1]->Map(0,nullptr,&v));bool match=!memcmp(v,ref.data(),bytes);b[i+1]->Unmap(0,nullptr);
 printf("mode=%d copies=%lld bytes=%lld match=%d\n",i,count[i],total[i],int(match));if(!match)return 7;}
}
