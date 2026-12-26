// SPDX-License-Identifier: Apache-2.0
// Only inspect our own DirectShow capture pin, never activate physical cameras.
#include <windows.h>
#include <dshow.h>
#include <dvdmedia.h>
#include <stdio.h>
#define TRY(x) do{HRESULT result=(x);if(FAILED(result)){printf("FAIL line %d hr=%08lx\n",__LINE__,result);return 1;}}while(0)
static void dispose(AM_MEDIA_TYPE *mt){
    if(mt->pUnk)mt->pUnk->Release();
    CoTaskMemFree(mt->pbFormat);CoTaskMemFree(mt);
}
static int probe(IMoniker *m){
    IBaseFilter *filter;
    TRY(m->BindToObject(NULL,NULL,IID_IBaseFilter,(void**)&filter));
    IGraphBuilder *graph;
    TRY(CoCreateInstance(CLSID_FilterGraph,NULL,CLSCTX_INPROC_SERVER,IID_IGraphBuilder,(void**)&graph));
    TRY(graph->AddFilter(filter,L"HoshiLink"));
    IEnumPins *pins;TRY(filter->EnumPins(&pins));
    IPin *pin;
    unsigned count=0,accepted=0;
    while(pins->Next(1,&pin,NULL)==S_OK){
        IAMStreamConfig *config=NULL;PIN_DIRECTION dir;
        if(SUCCEEDED(pin->QueryDirection(&dir))&&dir==PINDIR_OUTPUT&&
           SUCCEEDED(pin->QueryInterface(IID_IAMStreamConfig,(void**)&config))){
            int n=0,len=0;TRY(config->GetNumberOfCapabilities(&n,&len));
            if(len<1||len>65536)return 2;
            BYTE *caps=(BYTE*)CoTaskMemAlloc(len);if(!caps)return 2;
            for(int i=0;i<n;i++){
                AM_MEDIA_TYPE *mt=NULL;
                if(config->GetStreamCaps(i,&mt,caps)!=S_OK||!mt)continue;
                BITMAPINFOHEADER *b=NULL;REFERENCE_TIME interval=0;
                if(mt->formattype==FORMAT_VideoInfo&&mt->cbFormat>=sizeof(VIDEOINFOHEADER)){
                    auto v=(VIDEOINFOHEADER*)mt->pbFormat;b=&v->bmiHeader;interval=v->AvgTimePerFrame;
                }else if(mt->formattype==FORMAT_VideoInfo2&&mt->cbFormat>=sizeof(VIDEOINFOHEADER2)){
                    auto v=(VIDEOINFOHEADER2*)mt->pbFormat;b=&v->bmiHeader;interval=v->AvgTimePerFrame;
                }
                if(b){
                    char name[5]={};memcpy(name,&mt->subtype.Data1,4);
                    if(mt->subtype==MEDIASUBTYPE_RGB32)strcpy(name,"RGB4");
                    for(int j=0;j<4;j++)if(name[j]<32||name[j]>126)name[j]='?';
                    printf("%ldx%ld %.2f fps %s ",b->biWidth,labs(b->biHeight),interval?1e7/interval:0,name);
                    HRESULT h=config->SetFormat(mt);count++;
                    if(h==S_OK){puts("SET OK");accepted++;}
                    else printf("SET %08lx\n",h);
                }
                dispose(mt);
            }
            CoTaskMemFree(caps);config->Release();
        }
        pin->Release();
    }
    pins->Release();graph->RemoveFilter(filter);filter->Release();graph->Release();
    printf("DirectShow offered=%u accepted=%u (negotiation only)\n",count,accepted);
    return accepted?0:2;
}
int main(){
    TRY(CoInitializeEx(NULL,COINIT_MULTITHREADED));
    ICreateDevEnum *dev;
    TRY(CoCreateInstance(CLSID_SystemDeviceEnum,NULL,CLSCTX_INPROC_SERVER,IID_ICreateDevEnum,(void**)&dev));
    IEnumMoniker *items=NULL;
    if(dev->CreateClassEnumerator(CLSID_VideoInputDeviceCategory,&items,0)!=S_OK)return 2;
    IMoniker *m;
    int rc=3;
    while(items->Next(1,&m,NULL)==S_OK){
        IPropertyBag *bag=NULL;bool ours=false;
        if(SUCCEEDED(m->BindToStorage(NULL,NULL,IID_IPropertyBag,(void**)&bag))){
            VARIANT v;VariantInit(&v);
            ours=SUCCEEDED(bag->Read(L"FriendlyName",&v,NULL))&&v.vt==VT_BSTR&&wcsstr(v.bstrVal,L"scrcpy MF 5.2");
            VariantClear(&v);bag->Release();
        }
        if(ours)rc=probe(m);
        m->Release();if(ours)break;
    }
    if(rc==3)puts("No scrcpy MF 5.2 DirectShow camera. Start HoshiLink camera or pattern first.");
    items->Release();dev->Release();CoUninitialize();return rc;
}
