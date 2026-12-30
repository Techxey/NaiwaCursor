#pragma once
#include <dirent.h>
#include <fcntl.h>
#include <string.h>
#include <strings.h>
#include <stdlib.h>
#include <unistd.h>
#include <errno.h>
#include <sys/event.h>
#include <sys/mount.h>
#include <sys/stat.h>
#include <sys/param.h>
#if __has_include(<sys/fsgetpath.h>)
#include <sys/fsgetpath.h>
#else
extern "C" ssize_t fsgetpath(char*,size_t,fsid_t*,uint64_t);
#endif
namespace Naiwa {
// Keep only identities and type badges, never file contents or complete filenames.
struct Badge {uint64_t id;char ext[12];};
struct Snapshot {
    Badge *items=nullptr;size_t n=0,capacity=0;
    static int cmp(const void *x,const void *y){
        auto a=((const Badge*)x)->id,b=((const Badge*)y)->id;return (a>b)-(a<b);
    }
    void clear(){free(items);items=nullptr;capacity=n=0;}
    bool has(uint64_t id)const{Badge b={id,{0}};return n&&bsearch(&b,items,n,sizeof(Badge),cmp);}
    bool list(const char *root) {
        DIR *d=opendir(root);if(!d)return false;
        n=0;
        for(;;){
            errno=0;auto e=readdir(d);
            if(!e){bool ok=!errno;closedir(d);if(n>1)qsort(items,n,sizeof(Badge),cmp);return ok;}
            const char *s=e->d_name;
            if(s[0]=='.'||s[0]=='~'||!strcasecmp(s,"desktop.ini")||!strcasecmp(s,"thumbs.db"))continue;
            if(e->d_type!=DT_REG&&e->d_type!=DT_LNK){
                if(e->d_type!=DT_UNKNOWN)continue;
                struct stat st;if(fstatat(dirfd(d),s,&st,AT_SYMLINK_NOFOLLOW)||(!S_ISREG(st.st_mode)&&!S_ISLNK(st.st_mode)))continue;
            }
            const char *ext=strrchr(s,'.');ext=ext?ext+1:"";
            if(!strcasecmp(ext,"tmp")||!strcasecmp(ext,"temp")||!strcasecmp(ext,"part")||!strcasecmp(ext,"crdownload")||!strcasecmp(ext,"download")||!strcasecmp(ext,"partial"))continue;
            if(n==capacity){
                size_t nc=capacity?capacity*2:64;
                Badge *tmp=(Badge*)realloc(items,nc*sizeof(Badge));if(!tmp){closedir(d);return false;}
                items=tmp;capacity=nc;
            }
            Badge &b=items[n++];b.id=e->d_ino;b.ext[0]=0;
            size_t k=strlen(ext);
            if(k<sizeof b.ext&&strspn(ext,"abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789")==k)memcpy(b.ext,ext,k+1);
        }
    }
};
struct Meals {
    int fd=-1,queue=-1,pending=0;
    bool failed=false;
    fsid_t volume={};char root[MAXPATHLEN]={},ext[12]={};
    Snapshot before,after;double next=0,due=0;
    void stop(){
        if(queue>=0)close(queue);if(fd>=0)close(fd);queue=fd=-1;
        pending=0;failed=false;before.clear();after.clear();
    }
    void start(const char* desktop){
        stop();if(!desktop||!desktop[0]||strlen(desktop)>=sizeof root){failed=true;return;}
        strcpy(root,desktop);
        fd=open(root,O_EVTONLY|O_CLOEXEC);queue=kqueue();
        struct statfs info;struct kevent change;
        EV_SET(&change,fd,EVFILT_VNODE,EV_ADD|EV_CLEAR,NOTE_WRITE|NOTE_DELETE|NOTE_RENAME|NOTE_REVOKE,0,nullptr);
        if(fd<0||queue<0||fstatfs(fd,&info)<0||kevent(queue,&change,1,nullptr,0,nullptr)<0||!before.list(root)){
            stop();failed=true;return;
        }
        volume=info.f_fsid;
    }
    bool poll(double t,bool busy){
        if(queue<0||t<next)return false;next=t+.10;
        struct kevent ev;struct timespec zero={};
        int count=kevent(queue,nullptr,0,&ev,1,&zero);
        if(count>0){
            if((ev.fflags&(NOTE_DELETE|NOTE_RENAME|NOTE_REVOKE))||!after.list(root)){
                stop();failed=true;return false;
            }
            for(size_t i=0;i<before.n;i++){
                const auto &b=before.items[i];
                if(after.has(b.id))continue;
                // A same-volume move still has a resolvable path. Only Finder Trash or a
                // vanished/inaccessible ID qualifies. A rename in place never reaches here.
                char path[MAXPATHLEN]={};
                if(fsgetpath(path,sizeof path,&volume,b.id)>0&&!strstr(path,"/.Trash/")&&!strstr(path,"/.Trashes/"))continue;
                if(!pending)strcpy(ext,b.ext);
                if(pending<3)pending++;
                due=t+.16;
            }
            auto tmp=before;before=after;after=tmp;
        }
        return pending&&!busy&&t>=due;
    }
};
}
