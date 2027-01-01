#include <stdio.h>
#include <string.h>
#include <stdlib.h>
#ifdef _WIN32
#include <windows.h>
#include <psapi.h>
#define SYM(h,n) GetProcAddress(h,n)
static double now(void){LARGE_INTEGER c,f;QueryPerformanceCounter(&c);QueryPerformanceFrequency(&f);return 1000.0*c.QuadPart/f.QuadPart;}
static double rss(void){PROCESS_MEMORY_COUNTERS m;GetProcessMemoryInfo(GetCurrentProcess(),&m,sizeof m);return m.WorkingSetSize/1e6;}
#else
#include <dlfcn.h>
#include <time.h>
#include <sys/resource.h>
#define SYM(h,n) dlsym(h,n)
static double now(void){struct timespec t;clock_gettime(CLOCK_MONOTONIC,&t);return t.tv_sec*1e3+t.tv_nsec/1e6;}
static double rss(void){struct rusage r;getrusage(RUSAGE_SELF,&r);
#ifdef __APPLE__
return r.ru_maxrss/1e6;
#else
return r.ru_maxrss/1e3;
#endif
}
#endif
typedef int (*f0)(void); typedef int (*fl)(const char*); typedef int (*fk)(long long,unsigned short,int,int); typedef int (*ft)(char*,int);
int main(int n,char**a){ double r0=rss(),t=now();
#ifdef _WIN32
 HMODULE h=LoadLibraryA(a[1]);
#else
 void*h=dlopen(a[1],RTLD_NOW); if(!h) puts(dlerror());
#endif
 if(!h) return 1; double l=now()-t; t=now(); ((f0)SYM(h,"np_create"))(); double c=now()-t;
 t=now(); int p=((fl)SYM(h,"np_layouts"))(a[2]); double y=now()-t;
 fk key=(fk)SYM(h,"np_key"); ft text=(ft)SYM(h,"np_text"); unsigned short w[]={0x22,0x23,0x30,0x20,0x14,0x31}; long long us=2000000; char b[256]; int good=1; double first=0;
 for(int j=0;j<4;j++){for(int i=0;i<6;i++)key(us+=50000,w[i],0,0); t=now(); key(us+=50000,0x39,2,1); if(!j)first=now()-t; int z=text(b,255); good&=z==12&&!memcmp(b,"\xd0\xbf\xd1\x80\xd0\xb8\xd0\xb2\xd0\xb5\xd1\x82",12);}
 t=now(); for(int i=0;i<100000;i++)key(us+=50000,i%7==6?0x39:w[i%7],i%7==6?2:0,i%7==6);
 printf("NUMBERS load %.1f ms, create %.1f ms, %d profiles %.1f ms, first word %.2f ms, 100k keys %.0f ms, rss %.0f -> %.0f MB, throw %d, correct %d\n",l,c,p,y,first,now()-t,r0,rss(),((f0)SYM(h,"np_throw"))(),good);
 return !good; }
