#include <mach-o/dyld.h>
#include <limits.h>
#include <stdlib.h>
#include <string.h>
#include <unistd.h>
#include <libgen.h>
#include <stdio.h>
int main(void){
 char path[PATH_MAX], full[PATH_MAX], node[PATH_MAX], script[PATH_MAX];
 uint32_t size=sizeof path;
 if(_NSGetExecutablePath(path,&size)||!realpath(path,full)) return 1;
 char *dir=dirname(full);
 if(snprintf(node,sizeof node,"%s/../Frameworks/Electron.app/Contents/MacOS/Electron",dir)>=sizeof node ||
    snprintf(script,sizeof script,"%s/../Resources/app",dir)>=sizeof script)return 1;
 unsetenv("ELECTRON_RUN_AS_NODE");unsetenv("NODE_OPTIONS");unsetenv("NODE_PATH");
 execl(node,node,script,(char*)NULL);
 perror("Qianchuan");return 1;
}
