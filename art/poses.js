'use strict';
const {sin,cos,abs,max,min,PI,exp}=Math,TAU=PI*2;
const clamp=x=>max(0,min(1,x)), lerp=(a,b,t)=>a+(b-a)*t;
const ease=(a,b,t)=>{const k=clamp((t-a)/(b-a));return k*k*(3-2*k)};
const bell=(t,a,b,c,d)=>ease(a,b,t)*ease(d,c,t);
const clips={
 idle:56, walk:22,run:16,stop:18,turn:15,click:12,right:25,clap:25,pull:22,pedal:20,
 laugh:64,dizzy:60,trip:56,change:23,wall:22,peek:27,
 look:53,pat:51,sit:42,hug:52,sleep:56,wake:24,
 chase:16,bump:22,watch:55,pillow:54,egg:12,ready:16,hop:16,solo:56,feast:126
};
function pose(key,t) {
 const phase=TAU*t,s=sin(phase),c=cos(phase),pulse=(n)=>sin(phase*n);
 const p={yaw:.12,look:-.09,nod:0,tilt:0,lean:0,sway:0,lift:0,wide:1,tall:1,deep:1,sit:0,
    arms:[0,0],reach:[0,0],kick:[0,0],step:[0,0],blink:false,open:0,gx:0,gy:0,joy:false};
 function down(k){p.tall=1-k;p.wide=1+.61*k;p.deep=1+.31*k}
 function sit(k){p.sit=k;p.lean=-.08*k;p.arms=[-.38*k,-.38*k]}
 function gait(fast){
   p.yaw=fast?1.14:.68;p.look=fast?-.19:-.18;p.lean=fast?.29:.074;p.sway=(fast?.04:.128)*s;
   p.gx=.83;p.nod=-p.lean*.48;p.tilt=-p.sway*.38;
   p.lift=fast?63*abs(c)**1.5:16*abs(c);
   for(let i=0;i<2;i++){
     const sign=i===0?-1:1;
     p.kick[i]=sign*c*(fast?.97:.52);
     p.step[i]=(fast?110:68)*max(0,sign*s);
     p.arms[i]=(fast?-.2:-.37)+.16*sign*c;
     p.reach[i]=fast?-1.17+.25*c*sign:-.05+sign*c*.66;
   }
 }
 function tumble(early){
   const a=ease(.02,.21,t),b=1-ease(.69,.94,t),fall=a*b;
   p.yaw=1.13-.98*ease(.42,.63,t)+.08*ease(.8,1,t);
   p.look=-.17-.39*bell(t,.37,.53,.61,.73);
   p.roll=-1.48*fall+.1*bell(t,.88,.94,.95,1);
   p.lift=-102*fall+82*bell(t,.01,.085,.1,.17)+65*bell(t,.69,.8,.83,.94);
   p.lean=.23*fall;p.nod=-.48*bell(t,.39,.5,.61,.75);
   p.tilt=.24*bell(t,.38,.51,.65,.79);p.gx=sin(phase*3.4);
   p.kick=[.68*fall,-.48*fall];p.step=[33*fall,10*fall];p.arms=[-.5*fall,.24*fall];p.blink=t>.16&&t<.39;
   p.reach=[.6*fall,.72*fall];down(.16*bell(t,.12,.21,.23,.34));
   if(early)p.gy=.64;
 }
 switch(key){
   case 'idle':
     down(.012*s);p.arms=[.047*s,.058*s];p.tilt=.031*s;p.look=-.08+.058*s;p.blink=t>.733&&t<.791;p.gx=.24*s;break;
   case 'walk':gait(false);break;
   case 'run':case 'chase':gait(true);if(key==='chase'){p.look=-.62;p.gx=-1;p.open=.29}break;
   case 'stop':{
     const j=bell(t,0,.22,.4,1);p.yaw=1.04-.82*ease(.33,1,t);p.look=-.19;p.lean=-.39*j+.11*sin(phase*2.25)*j;
     p.arms=[.4*j,.53*j];p.reach=[1.15*j,.98*j];p.kick=[-j*.79,-j*.5];p.gx=.9;
     down(.19*j+.077*sin(phase*2.3)*j);p.open=.4*j;break}
   case 'turn':
     p.yaw=lerp(-.92,.93,ease(0,.75,t));p.look=max(-.55,min(.18,lerp(-.92,.93,ease(.22,.98,t))-p.yaw));
     p.sway=-.148*sin(t*PI);p.gx=lerp(-.96,.94,ease(.14,.66,t));p.tilt=.075*s;
     p.arms=[.41*s,-.45*s];p.lift=24*sin(PI*t);break;
   case 'click':{
     const a=bell(t,.03,.31,.47,.93);p.yaw=.17;p.look=.18*a;p.gx=1;p.tilt=-.15*a;
     p.arms=[-.29*a,.63*s-.1*a];p.shift=64*a;p.reach=[-.37*a,.17*a];p.blink=t>.27&&t<.46;
     down(.115*a-.042*bell(t,.53,.69,.71,1));break}
   case 'right':{
     const a=bell(t,0,.23,.72,1);p.tilt=-.31*a;p.look=.36*a;p.arms=[-.87*a,.7*a];p.gx=.85;p.gy=.56;
     p.open=.24*a;p.nod=-.13*a;p.sway=-.077*a;break}
   case 'clap':{
     const a=bell(t,0,.21,.78,1),hit=abs(sin(PI*(t-.295)*2.55));
     p.grip=[a,106+hit*128,516+40*hit,338];p.blink=a>.9;p.joy=true;p.open=.61*a;
     p.lift=a*(1-hit)*96;p.yaw=.045;p.tilt=.058*s;break}
   case 'pull':
     p.yaw=1.12;p.look=-.25;p.lean=-.225+.06*s;p.gx=.98;p.nod=.13;
     p.reach=[1.47,1.33];p.arms=[-.085+.04*s,-.08+.04*s];p.kick=[.6*c,-.6*c];p.step=[75*max(0,s),75*max(0,-s)];
     p.lift=18*abs(s);down(.083+.029*s);break;
   case 'pedal':
     p.yaw=.79;p.look=-.41;p.lean=-.22;p.nod=.085;p.kick=[-.21+1.02*c,-.21-1.02*c];p.step=[97+71*s,97-71*s];p.arms=[.43+.34*s,.43-.34*s];p.lift=87+17*c;p.open=.34;break;
   case 'laugh':{
     const a=bell(t,0,.14,.83,1),w=pulse(7);sit(bell(t,.47,.69,.81,1));p.grip=[a,153,364+23*w,302];
     p.sway=.096*pulse(3)*a;p.nod=(-.44+.097*w)*a;p.lean-=a*.095;p.blink=a>.6;p.joy=true;p.open=a*(.91+.08*w);down(a*(.084+.063*w));p.tilt=.08*s;break}
   case 'dizzy':{
     const a=bell(t,0,.06,.43,.6),q=bell(t,.45,.67,.76,.99);
     p.yaw=TAU*ease(.12,.65,t)+.13;p.sway=.23*pulse(3)*a;p.tilt=.18*pulse(3)*a;
     p.roll=-1.37*q;p.lift=-84*q;p.gx=pulse(5);p.gy=cos(phase*5);p.blink=q>.79;p.open=.54*a;p.arms=[.62*a,.59*a];break}
   case 'trip':tumble(true);break;
   case 'change':p.shrink=ease(0,.81,t);p.arms=[-.29*p.shrink,-.32*p.shrink];p.yaw=.06;p.look=0;down(.37*ease(.08,.94,t));p.blink=t>.39;break;
   case 'wall':{
     const a=bell(t,0,.14,.19,.39),w=sin((t-.34)*PI*5)*ease(.31,.4,t)*ease(1,.4,t);
     p.yaw=.5+.14*s;p.wide=1-.40*a+.185*w;p.tall=1+.063*a-.097*w;
     p.deep=1-.36*a+.14*w;p.blink=a>.72;p.lean=-.155*w;p.arms=[a,.55*a];p.open=.61*a;break}
   case 'peek':p.tilt=-.24+.046*s;p.sway=-.056;p.look=.075;p.gx=1;p.gy=.57*s;p.blink=t>.53&&t<.63;p.arms=[-.52,.45];p.reach=[-.29,.27];break;
   case 'look':p.look=.41*s;p.gx=sin(phase+.28);p.tilt=.07*s;p.blink=(t>.21&&t<.27)||(t>.66&&t<.72);p.arms=[-.17,-.13];break;
   case 'pat':{
     const a=bell(t,0,.21,.79,1),w=(pulse(3)+1)*.5;
     p.nod=.37*a;p.gy=-1;p.grip=[a,98,324+32*w,263+87*w];p.sway=.03*s;
     p.tilt=.077*s;down(.047*a*(1-w));break}
   case 'sit':
     sit(1);p.nod=.03*s;p.kick=[.46*s,-.46*s];p.step=[25*(1-s),25*(1+s)];p.tilt=.087*s;p.gx=.4*s;p.blink=t>.8&&t<.88;break;
   case 'hug':{
     sit(1);const a=ease(.035,.39,t);p.grip=[a,148,374,401];p.nod=.09+.088*s;
     p.egg=[lerp(-420,0,a),lerp(268,328,a)+7*s,lerp(-135,375,a),.35,.04,.11*s,t>.83&&t<.91];
     p.tilt=.06*s;p.joy=true;p.blink=t>.77&&t<.96;break}
   case 'solo':case 'sleep':
     sit(1);p.grip=key==='sleep'?[1,150,376,416]:[1,99,315,316];
     if(key==='sleep')p.egg=[0,329,377,.34,0,.025*s,true];p.blink=true;p.nod=.23+.026*s;
     p.tilt=-.135;p.open=.85*bell(t,0,.09,.16,.28);down(.09+.024*s);break;
   case 'wake':{
     const a=1-ease(.04,.46,t),h=bell(t,.08,.37,.48,.77);sit(a);p.arms=[1.03*h,.9*h];p.open=.84*h;
     p.blink=t<.12;p.lift=148*h;p.tilt=.11*s;down(.085*a+.117*bell(t,.64,.76,.79,.94));break}
   case 'bump':{
     const a=bell(t,.17,.34,.39,.94);p.yaw=.7;p.look=-.61*a;p.gx=-1;
     p.lean=.36*a;p.arms=[.88*a,.74*a];p.lift=98*a;p.step=[49*a,0];p.open=.79*a;p.tilt=.11*s;break}
   case 'watch':tumble(false);break;
   case 'pillow':
     p.roll=-1.36;p.lift=-66+7*s;p.tilt=-.095;p.yaw=.046;p.gx=.05;p.nod=.05;p.blink=true;p.arms=[-.79,-.45];p.reach=[1.04,.4];down(.045+.015*s);break;
   case 'feast':{
     // Notice the icon, draw it in, chew twice, swell and pop into the egg.
     const bite=bell(t,.025,.15,.218,.263),gulp=bell(t,.244,.285,.301,.355);
     const fill=ease(.30,.626,t),fold=ease(.644,.724,t);
     const wave=sin((t-.33)*TAU*4.7)*bell(t,.33,.46,.62,.714);
     if(t>=.725){
       const k=t-.725;
       p.onlyEgg=true;p.yaw=.09*sin(k*TAU*3.63);
       p.blink=k<.032||(k>.166&&k<.198);
       p.roll=.165*exp(-11*k)*sin(k*TAU*6);
       p.lift=108*4*clamp(k/.108)*(1-clamp(k/.108))+17*bell(k,.11,.127,.129,.149);
       p.eggSize=1.12-.065*ease(.724,.95,t)-.077*bell(k,.091,.107,.11,.125);
       break;
     }
     const chew=bell(t,.26,.27,.32,.35);
     p.yaw=.12+.15*bell(t,0,.085,.12,.198)-.12*ease(.145,.23,t);
     p.look=.035*bite;p.gx=bell(t,0,.06,.151,.22);p.gy=.8*bite-.94*bell(t,.33,.435,.56,.652);
     p.nod=-.095*bite-.21*gulp+.14*bell(t,.33,.441,.558,.649);
     p.open=1.29*bite+chew*.22*(1+cos((t-.28)*TAU*23))+.28*bell(t,.535,.584,.614,.656);
     p.arms=[.53*bite+.31*gulp,.72*bite+.27*gulp];
     p.grip=[bell(t,.315,.449,.649,.712),121+48*fill,370+23*wave,326+26*fill];
     p.blink=t>.241&&t<.329||t>.608;p.joy=t<.336;
     p.meal={volume:fill+.031*wave,throat:t>.24&&t<.374?lerp(612,234,ease(.246,.374,t)):0,fold};
     p.shrink=fold*.62;
     down(.078*gulp+.021*chew+.014*wave+.096*bell(t,.595,.65,.666,.73));
     break}
   case 'egg':p.onlyEgg=true;p.yaw=.12*s;p.blink=t>.55&&t<.71;break;
   case 'ready':sit(ease(0,1,t));p.arms=[-.22,-.22];down(.047*sin(PI*t));break;
   case 'hop':p.lift=140*4*t*(1-t);p.arms=[.75*sin(PI*t),.69*sin(PI*t)];p.open=.51*sin(PI*t);down(-.1*s);break;
   default: throw Error(key)
 }
 return p
}
module.exports={pose,clips};
