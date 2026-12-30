#include "../Motion.hpp"
#include <stdio.h>
using namespace Naiwa;
int main(int argc,char**argv) {
    if(argc!=2||!freopen(argv[1],"r",stdin))return 2;
    Motion m; unsigned seen=0;int step=0;
    for(;;) {
        double t,x,y,p; Reading r;
        int start,down,press,up,right,meal,pair,secrets,eat,choice,a,face,edge,sign,size,delay;
        int n=scanf("%d%lf%lf%lf%d%d%d%d%d%d%d%d%d%d%d%d%lf%lf%lf%lf%lf%d%lf%lf%lf%d%d%d",
            &start,&t,&r.X,&r.Y,&r.Wheel,&down,&press,&up,&right,&meal,&pair,&secrets,&eat,&choice,&size,&delay,
            &r.Scale,&r.Monitor.Left,&r.Monitor.Top,&r.Monitor.Right,&r.Monitor.Bottom,&a,&x,&y,&p,&face,&edge,&sign);
        if(n==EOF)break;
        if(n!=28) return 3;
        if(start)m=Motion();
        r.Down=down;r.Press=press;r.Up=up;r.Right=right;r.Meal=meal;
        m.Pair=pair;m.Secrets=secrets;m.EatFiles=eat;m.Choice=choice;m.Size=size;m.Delay=delay;
        m.Update(r,t);step++;
        if(m.Action!=a || m.Facing!=face || m.Edge!=edge || m.WheelSign!=sign ||
           !(fabs(m.X-x)<.00001&&fabs(m.Y-y)<.00001&&fabs(m.Progress()-p)<1e-7)){
            fprintf(stderr,"Mismatch at sample %d: %d -> %d, %.10f %.10f %.10f -> %.10f %.10f %.10f\n",step,a,(int)m.Action,x,y,p,m.X,m.Y,m.Progress());
            return 1;
        }
        seen|=1u<<a;
    }
    printf("%d samples compared, actions mask 0x%x\n",step,seen);
    return (seen&0x7ffffff)==0x7ffffff?0:4;
}
