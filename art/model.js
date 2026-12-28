 const {min,max,abs,exp,pow,cos,sin,atan2,sqrt,PI,floor,ceil}=Math;
 const tau=2*PI,clamp=(x,l=0,h=1)=>min(h,max(l,x)),mix=(a,b,f)=>a+(b-a)*f,sg=(a,b)=>Math.sign(a)*pow(abs(a),b);
 const T=(x=0,y=0,z=0,pan=0,tilt=0,roll=0)=>{
   const a=cos(pan),b=sin(pan),c=cos(tilt),d=sin(tilt),e=cos(roll),f=sin(roll);
   return [a*e+b*d*f,-a*f+b*d*e,b*c,x,c*f,c*e,-d,y,-b*e+a*d*f,b*f+a*d*e,a*c,z];
 };
 function compose(a,b){
   const t=[];
   for(let i=0;i<12;i+=4)for(let j=0;j<4;j++)t[i+j]=a[i]*b[j]+a[i+1]*b[4+j]+a[i+2]*b[8+j]+(j===3?a[i+3]:0);
   return t;
 }
 const part=(parent,...args)=>compose(parent,T(...args));

 const norm=(p)=>{const l=sqrt(p[0]*p[0]+p[1]*p[1]+p[2]*p[2])||1;return [p[0]/l,p[1]/l,p[2]/l]};
 const sub=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]];
 const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
 const cream=[255,247,167],coffee=[83,49,38],shine=[255,255,254];
 const hue=(a,b,k)=>a.map((v,i)=>mix(v,b[i],k)),mul=(c,f)=>c.map(x=>x*f);
 const ease=(a,b,v)=>{const x=clamp((v-a)/(b-a));return x*x*(3-2*x)};
 // Local parametric surfaces with periodic seams. Every point carries its own normal and material.
 function surface(n,m,sample,paint,kind=0,ends=true){
   const v=new Float32Array((m+1)*n*9),points=[];
   for(let j=0;j<=m;j++)for(let i=0;i<n;i++)points.push(sample(tau*i/n,j/m));
   for(let j=0;j<=m;j++)for(let i=0;i<n;i++){
     const ix=j*n+i,p=points[ix],s=ix*9;
     const u=sub(points[j*n+(i+1)%n],points[j*n+(i+n-1)%n]);
     const w=sub(points[min(j+1,m)*n+i],points[max(j-1,0)*n+i]);
     const normal=norm(cross(u,w));
     const color=typeof paint==='function'?paint(p,tau*i/n,j/m):paint;
     v.set(p,s);v.set(normal,s+3);v.set(color,s+6);
   }
   if(ends)for(const j of [0,m]){
     const a=[0,0,0];
     for(let i=0;i<n;i++)for(let k=0;k<3;k++)a[k]+=v[(j*n+i)*9+3+k];
     const nn=norm(a);
     for(let i=0;i<n;i++)v.set(nn,(j*n+i)*9+3);
   }
   return {n,m,v,kind};
 }
 let W,H,U,frame,rgba,depth,buf;
 function buffer(q){
   U=q;W=2*ceil(860*U);H=2*ceil(805*U);
   rgba=new Uint8ClampedArray(W*H*4);depth=new Float32Array(W*H);buf=new Float32Array(max(15000,figure.v.length/3)*6);
 }
 // Orthographic Z-buffer with interpolated vertex light, rim and reflected fill.
 function tri(a,b,c){
   const ax=buf[a],ay=buf[a+1],ex=buf[b]-ax,ey=buf[b+1]-ay,fx=buf[c]-ax,fy=buf[c+1]-ay;
   const det=ex*fy-ey*fx;
   if(det>-.00002)return;
   const x0=max(0,ceil(ax+min(0,ex,fx))),x1=min(W-1,floor(ax+max(0,ex,fx)));
   const y0=max(0,ceil(ay+min(0,ey,fy))),y1=min(H-1,floor(ay+max(0,ey,fy)));
   if(x0>x1||y0>y1)return;
   const du=fy/det,dv=-ey/det,iu=-fx/det,iv=ex/det;
   const z0=buf[a+2],zu=buf[b+2]-z0,zv=buf[c+2]-z0;
   for(let y=y0;y<=y1;y++){
     let u=(x0-ax)*du+(y-ay)*iu,v=(x0-ax)*dv+(y-ay)*iv;
     for(let x=x0,p=y*W+x0;x<=x1;x++,p++,u+=du,v+=dv){
       if(u<-.00005||v<-.00005||u+v>1.00005)continue;
       const z=z0+zu*u+zv*v;if(z<depth[p])continue;
       depth[p]=z;const t=1-u-v,i=p*4;
       rgba[i]=t*buf[a+3]+u*buf[b+3]+v*buf[c+3];
       rgba[i+1]=t*buf[a+4]+u*buf[b+4]+v*buf[c+4];
       rgba[i+2]=t*buf[a+5]+u*buf[b+5]+v*buf[c+5];rgba[i+3]=255;
     }
   }
 }
 function draw(t,mesh,ao=1,sx=1,sy=1,sz=1){
   const {v,n,m,kind}=mesh;
   for(let j=0,s=0;j<v.length;j+=9,s+=6){
     const x=v[j]*sx,y=v[j+1]*sy,z=v[j+2]*sz;
     const xx=t[0]*x+t[1]*y+t[2]*z+t[3],yy=t[4]*x+t[5]*y+t[6]*z+t[7],zz=t[8]*x+t[9]*y+t[10]*z+t[11];
     buf[s]=W/2+xx*U;buf[s+1]=(1280-yy)*U;buf[s+2]=zz;
     let a=v[j+3]/sx,b=v[j+4]/sy,c=v[j+5]/sz;
     const inv=1/(sqrt(a*a+b*b+c*c)||1);a*=inv;b*=inv;c*=inv;
     const nx=t[0]*a+t[1]*b+t[2]*c,ny=t[4]*a+t[5]*b+t[6]*c,nz=t[8]*a+t[9]*b+t[10]*c;
     const glow=kind===2||kind===4?1:clamp(.704+(.33*ny+.249*nz-.091*nx)/(sqrt(nx*nx+ny*ny+nz*nz)||1),.61,1.13);
     buf[s+3]=v[j+6]*glow;buf[s+4]=v[j+7]*glow;buf[s+5]=v[j+8]*glow;
   }
   for(let j=0;j<m;j++)for(let i=0;i<n;i++){
     const a=(j*n+i)*6,b=i===n-1?a-(n-1)*6:a+6,c=a+n*6,d=b+n*6;
     tri(a,b,c);tri(c,b,d);
   }
 }

 // Contours measured from the supplied front and side views. World units are reference pixels above the floor.
 const profile=[
  [103,2,-8,10],[107,72,-95,107],[121,137,-161,185],[141,183,-199,230],[161,212,-224,254],[181,235,-241,268],[201,254,-253,275],[221,266,-262,279],[241,276,-269,281],[261,282,-274,280],[281,286,-278,278],[301,288,-280,274],[325,289,-282,270],[350,289,-281,262],[380,289,-276,252],[400,285,-273,244],[425,279,-269,234],[460,268,-261,221],[500,252,-253,213],[540,239,-245,217],[561,233,-242,223],[581,228,-240,228],[601,224,-238,232],[621,222,-236,232],[641,221,-233,228],[661,220,-231,222],[681,218,-229,219],[701,215,-225,217],[721,212,-221,215],[741,208,-217,206],[761,203,-210,194],[781,195,-202,183],[801,185,-192,172],[821,172,-178,157],[841,154,-160,140],[861,127,-137,118],[875,101,-113,93],[887,68,-82,62],[894,42,-54,36],[899,1,-9,-7]
 ];
 const sleeve=[[176,477,115,120],[220,471,96,114],[260,470,70,101],[303,476,64,96],[337,481,64,88],[371,488,63,81],[398,492,55,70],[418,492,46,58],[430,491,31,43],[436,491,6,9]];
 const heel=[[-1,138,53,-59,76],[3,138,77,-79,97],[10,138,85,-91,109],[26,138,90,-99,115],[60,138,94,-110,114],[99,138,97,-121,113],[151,138,102,-142,121],[197,136,107,-143,118],[238,130,74,-116,86],[261,127,15,-41,24]];
 function section(p,t){
   let i=0;
   while(i<p.length-2&&p[i+1][0]<t)i++;
   const a=p[max(i-1,0)],b=p[i],c=p[i+1],d=p[min(i+2,p.length-1)];
   const w=c[0]-b[0],u=clamp((t-b[0])/w),j=u*u,k=j*u;
   const out=[];
   for(let h=1;h<b.length;h++){
     const m=(c[h]-a[h])*w/(c[0]-a[0]),n=(d[h]-b[h])*w/(d[0]-b[0]);
     out.push((2*k-3*j+1)*b[h]+(k-2*j+u)*m+(3*j-2*k)*c[h]+(k-j)*n);
   }
   return out;
 }
 function front(x,y){
   const [r,b,f]=section(profile,y);
   return (f+b)/2+(f-b)/2*sqrt(max(.00001,1-(x/r)**2));
 }
 const merge=(a,b,k)=>min(a,b)-max(0,k-abs(a-b))**2/(4*k);
 // Surface nets for a watertight soft body with continuous shoulders, thumbs and hips.
 function sculpt(delta){
   const nx=Math.ceil(950/delta)+1,ny=Math.ceil(980/delta)+1,nz=Math.ceil(650/delta)+1,sl=nx*ny;
   const field=new Float32Array(sl*nz),cells=new Int32Array(field.length);
   const px=i=>(i-(nx-1)*.5)*delta,py=j=>j*delta-38.4,pz=k=>(k-(nz-1)*.5)*delta;
   const legs=Array.from({length:ny},(_,j)=>section(heel,py(j)));
   const hips=Array.from({length:ny},(_,j)=>section(profile,py(j)));
   const arms=Array.from({length:nx},(_,i)=>section(sleeve,abs(px(i))));
   for(let j=0;j<ny;j++){
     const y=py(j),[r,b,f]=hips[j],z0=(b+f)/2,rz=(f-b)/2;
     const [lx,rx,lb,lf]=legs[j],lz=(lb+lf)/2,rl=(lf-lb)/2;
     for(let i=0;i<nx;i++){
       const x=abs(px(i)),[ay,ry,ra]=arms[i],xb=(x/r)**2,xt=((x-lx)/rx)**2,ya=((y-ay)/ry)**2;
       for(let k=0;k<nz;k++){
         const z=pz(k);
         let d=max(103-y,y-899,(sqrt(xb+((z-z0)/rz)**2)-1)*min(r,rz));
         if(y<288&&x<285){
           const dl=max(-y,y-261,(sqrt(xt+((z-lz)/rl)**2)-1)*min(rx,rl));
           d=merge(d,dl,35);
         }
         if(x>151&&y>309&&y<638){
           let da=max(176-x,x-436,(sqrt(ya+((z+5)/ra)**2)-1)*ry);
           const finger=(sqrt(((x-353)/28)**2+((y-529)/41)**2+((z-7)/42)**2)-1)*30;
           da=merge(da,finger,16);d=merge(d,da,41);
         }
         field[i+nx*j+sl*k]=d;
       }
     }
   }
   const verts=[],idx=[],corn=[0,1,nx,nx+1,sl,sl+1,sl+nx,sl+nx+1];
   const edges=[];
   for(let a=0;a<8;a++)for(const axis of [1,2,4])if(!(a&axis))edges.push([a,a+axis]);
   function quad(p,s,t,inside){
     const a=cells[p],b=cells[p-s],c=cells[p-s-t],d=cells[p-t];
     if(inside)idx.push(a,b,c,a,c,d);else idx.push(a,c,b,a,d,c);
   }
   for(let k=0;k<nz-1;k++)for(let j=0;j<ny-1;j++)for(let i=0;i<nx-1;i++){
     const index=i+j*nx+k*sl;
     let mask=0;
     for(let m=0;m<8;m++)if(field[index+corn[m]]<0)mask|=1<<m;
     if(!mask||mask===255)continue;
     let x=0,y=0,z=0,num=0;
     for(let e=0;e<12;e++){
       const a=edges[e][0],b=edges[e][1];
       if(((mask>>a)&1)===((mask>>b)&1))continue;
       const f=field[index+corn[a]],t=f/(f-field[index+corn[b]]);
       x+=mix(a&1,b&1,t);y+=mix((a>>1)&1,(b>>1)&1,t);z+=mix(a>>2,b>>2,t);num++;
     }
     cells[index]=verts.length/3;
     verts.push(px(i)+delta*x/num,py(j)+delta*y/num,pz(k)+delta*z/num);
     const flag=mask&1;
     if(flag!==((mask>>1)&1))quad(index,nx,sl,flag);
     if(flag!==((mask>>2)&1))quad(index,sl,1,flag);
     if(flag!==((mask>>4)&1))quad(index,1,nx,flag);
   }
   const v=new Float32Array(verts),faces=new Uint32Array(idx),tmp=new Float32Array(v.length),deg=new Uint16Array(v.length/3);
   for(let round=0;round<5;round++){
     tmp.fill(0);deg.fill(0);
     for(let j=0;j<faces.length;j+=3)for(let h=0;h<3;h++){
       const a=faces[j+h],b=faces[j+(h+1)%3];
       deg[a]++;deg[b]++;
       for(let n=0;n<3;n++){tmp[3*a+n]+=v[3*b+n];tmp[3*b+n]+=v[3*a+n]}
     }
     for(let i=0;i<v.length;i++)v[i]=mix(v[i],tmp[i]/deg[floor(i/3)],.59);
   }
   const weights=new Float32Array(v.length/3*5);
   for(let i=0,q=0;i<v.length;i+=3,q+=5){
     const x=abs(v[i]),y=v[i+1],z=v[i+2];
     weights[q]=ease(210,344,x)*ease(330,426,y)*ease(638,554,y)*ease(200,96,abs(z));
     weights[q+1]=ease(242,78,y)*ease(175,85,abs(z))*ease(142,74,abs(x-138));
     weights[q+2]=ease(375,586,y);
     weights[q+3]=1-.13*ease(170,105,y)*ease(300,220,y)*ease(230,45,x)-.105*ease(46,0,abs(x-265))*ease(123,40,abs(z))*ease(140,10,abs(y-450));
     weights[q+4]=ease(0,899,y);
   }
   return {v,faces,weights,out:new Float32Array(v.length),norms:new Float32Array(v.length)};
 }
 const figure=sculpt(9);
 function skin(fg,base,top,arm,leg,feet,grip,meal){
   const {v,faces,out,norms,weights:w}=fg;
   for(let i=0,q=0;i<v.length;i+=3,q+=5){
     const x=v[i],y=v[i+1],z=v[i+2],a=w[q],l=w[q+1],h=w[q+2],id=x>0?1:0;
     const mat=a>0?arm[id]:leg[id],t=a+l;
     for(let k=0;k<3;k++){
       const j=k*4;
       let bp=base[j]*x+base[j+1]*y+base[j+2]*z+base[j+3];
       if(h>0)bp=mix(bp,top[j]*x+top[j+1]*y+top[j+2]*z+top[j+3],h);
       out[i+k]=t>0?mix(bp,mat[j]*x+mat[j+1]*y+mat[j+2]*z+mat[j+3],t):bp;
     }
     if(grip && a>0){
       // Curl both forearms around the belly, preserving the thumb ridges.
       const [weight,tx,ty,tz]=grip,side=x>0?1:-1,p=clamp((abs(x)-236)/166,0,1.22);
       const X=236*(1-p)**2+2*p*(1-p)*376+p*p*tx,Z=2*p*(1-p)*tz*.89+tz*p*p;
       const dx=(375-236)*(1-p)+(tx-375)*p,dz=tz*(.85-.7*p),inv=1/sqrt(dx*dx+dz*dz);
       const ax=side*(X-z*dz*inv),ay=y+(ty-487)*p,az=Z+z*dx*inv;
       for(let k=0;k<3;k++){
         const j=4*k;
         out[i+k]=mix(out[i+k],base[j]*ax+base[j+1]*ay+base[j+2]*az+base[j+3],a*weight);
       }
     }
   }
   // A travelling swallow, then radial displacement of the belly below the chin.
   // Recompute the normals on this new surface so the highlight moves with the volume.
   if(meal){
     const {volume,throat,fold}=meal;
     for(let i=0,q=0;i<v.length;i+=3,q+=5){
       const y=v[i+1],arm=w[q],leg=w[q+1],front=ease(-180,160,v[i+2]);
       const mask=exp(-(((y-345)/240)**2))*ease(40,155,y)*ease(559,396,y)*(1-leg);
       const gulp=throat>0?exp(-(((y-throat)/84)**2))*ease(543,488,y)*ease(215,325,y):0;
       const b=mask*volume;
       out[i]*=1+.526*b*(1-.73*arm)+.022*gulp;
       out[i+2]*=1+.47*b;
       out[i+2]+=front*(26*gulp+36*b);
       out[i+1]+=b*(y-331)*.39;
       if(fold){
         out[i]*=1-fold*.43;out[i+2]*=1-fold*.48;
         out[i+1]=mix(out[i+1],445+(out[i+1]-445)*.74,fold);
       }
     }
   }
   norms.fill(0);
   for(let e=0;e<faces.length;e+=3){
     const a=3*faces[e],b=3*faces[e+1],c=3*faces[e+2],x=out[b]-out[a],y=out[b+1]-out[a+1],z=out[b+2]-out[a+2],u=out[c]-out[a],p=out[c+1]-out[a+1],r=out[c+2]-out[a+2];
     const xx=y*r-z*p,yy=z*u-x*r,zz=x*p-y*u;
     norms[a]+=xx;norms[b]+=xx;norms[c]+=xx;
     norms[a+1]+=yy;norms[b+1]+=yy;norms[c+1]+=yy;
     norms[a+2]+=zz;norms[b+2]+=zz;norms[c+2]+=zz;
   }
   for(let i=0,q=0,s=0;i<v.length;i+=3,q+=5,s+=6){
     const a=norms[i],b=norms[i+1],c=norms[i+2],inv=1/(sqrt(a*a+b*b+c*c)||1);
     const x=a*inv,y=b*inv,z=c*inv;
     buf[s]=W*.5+out[i]*U;buf[s+1]=(1280-out[i+1])*U;buf[s+2]=out[i+2];
     const key=clamp(.48+.55*(.764*y+.625*z-.152*x));
     const l=.562+.463*key+.068*max(0,z)+.035*max(0,.65*x+.76*y);
     const ao=w[q+3]*(1-.12*ease(65,0,v[i+1])*(1-feet));
     const crown=clamp(y*.87+z*.4+.22*x),edge=clamp(1-z);
     const hot=crown**6*(.25+.75*w[q+4]),rim=edge*edge*clamp(.48+y*.66+x*.5);
     const sheen=clamp(-.31*x+.58*y+.75*z)**9;
     const t=w[q+4];
     buf[s+3]=ao*((255+6*t)*l+24*hot+22*rim+7*sheen+10*edge);
     buf[s+4]=ao*((201+21*t)*l+38*hot+20*rim+7*sheen+1);
     buf[s+5]=ao*((94+20*t)*l+45*hot+29*rim+7*sheen+13*edge+7);
   }
   for(let i=0;i<faces.length;i+=3)tri(6*faces[i],6*faces[i+1],6*faces[i+2]);
 }
 // The rings and pupils wrap the face's surface. A thin second layer carries the catchlights.
 function eyeSurface(sign,x,y,blink=1){
   const c=.946,s=.325*sign;
   const ax=sign*128+c*x*48-s*y*58;
   const ay=734+(s*x*48+c*y*58)*blink;
   return [ax,ay,front(ax,ay)+2.7+blink*15*sqrt(max(0,1-x*x-y*y))];
 }
 const rings=[-1,1].map(sign=>surface(66,23,(u,r)=>eyeSurface(sign,sin(u)*r,cos(u)*r),
   (p,u,r)=>{
     const shade=.95+.042*cos(u)-.023*sin(u);
     let color=hue([255,254,182],[227,209,122],ease(.64,.95,r)*(1-cos(u)*.45));
     color=hue(color,[126,95,36],ease(.923,.988,r)*.95);
     return mul(color,shade)
   },2,false));
 function pupil(sign,lookX,lookY){
   const gx=lookX*.092-sign*.018,gy=-.065+lookY*.084;
   return surface(46,10,(u,r)=>{
     const p=eyeSurface(sign,gx+.706*r*sin(u),gy+.695*r*cos(u));
     p[2]+=1.8+3*(1-r*r);return p;
   },(p,u,r)=>{
     const shine=clamp(.48*cos(u)-.28*sign*sin(u))**2;
     return hue([12+23*shine,10+23*shine,13+24*shine],[53,42,27],ease(.91,1,r)*.66);
   },2,false);
 }
 function sparkle(sign,lookX,lookY){
   return surface(20,5,(u,r)=>{
     const p=eyeSurface(sign,lookX*.092-sign*.283+.153*r*sin(u),.315+lookY*.084+.127*r*cos(u));
     p[2]+=6.35;return p
   },(p,u,r)=>mul([223,222,212],.93-.24*r*r),2,false);
 }
 function ribbon(fn,col){
   return surface(56,3,(u,t)=>fn(u/tau*56/55,t),col,2,false);
 }
 const lip=thickness=>ribbon((u,t)=>{
   const q=u*2-1,x=q*78-3,y=614.3+16.9*q*q+(t-.5)*(1-q*q)*thickness;
   return [x,y,front(x,y)+2.05]
 },(p,u,t)=>hue([71,40,27],[96,60,49],t));
 const mouth=lip(10.2),iconMouth=lip(21);
 const lids=[-1,1].map(sign=>ribbon((u,t)=>{
   const q=2*u-1,x=sign*127+q*42,y=729+10*q*q+(t-.5)*(1-q**4)*14;
   return [x,y,front(x,y)+1.92]
 },coffee));
 function face(mat,gx,gy,blink,open=0,cheer=false){
   if(open>.08)draw(mat,laughMouth(open));else draw(mat,desktopSmile);
   for(let i=0;i<=1;i++){
     const sign=2*i-1;
     if(blink){draw(mat,cheer?joy[i]:lids[i]);continue}
     draw(mat,rings[i]);
     draw(mat,pupil(sign,gx,gy));
     draw(mat,sparkle(sign,gx,gy));
   }
 }
 const desktopSmile=lip(15);
 const joy=[-1,1].map(sign=>ribbon((u,t)=>{
   const q=2*u-1,x=sign*125+q*45,y=716+26*(1-q*q)+(t-.5)*(1-q**4)*19;
   return [x,y,front(x,y)+3];
 },coffee));
 function laughMouth(open){
   return surface(56,18,(u,r)=>{
     const x=106*r*sin(u),y=600+22*(x/106)**2+(10+open*57)*cos(u)*r;
     return [x,y,front(x,y)+4];
   },([x,y],u,r)=>{
     let c=hue([68,28,28],[129,41,40],clamp((618-y)/55));
     if(y<583-x*x*.004)c=[244,114,115];
     return hue(c,[91,49,34],ease(.87,1,r));
   },2,false);
 }
 const eggProfile=[[0,2],[6,125],[11,157],[21,193],[51,251],[91,298],[131,328],[171,352],[211,369],[251,382],[291,390],[331,395],[371,395],[411,392],[451,386],[491,378],[531,367],[571,354],[611,338],[651,320],[691,297],[731,271],[771,242],[811,206],[851,156],[871,120],[881,96],[891,64],[896,26],[898,1]];
 const egg=surface(96,74,(a,v)=>{
   const h=449-449*cos(v*PI),r=section(eggProfile,h)[0];
   return [r*sin(a),h,r*cos(a)];
 },([x,y,z])=>hue([250,189,83],[255,231,145],y/899));
 function eggshell(x,y){return sqrt(max(0,section(eggProfile,y)[0]**2-x*x))}
 const eggEyes=[-1,1].map(side=>surface(64,38,(u,r)=>{
   const x=side*128+52*sin(u)*r,y=724+55*cos(u)*r;
   return [x,y,eggshell(x,y)+5+11*(1-r*r)]
 },([x,y,z],u,r)=>{
   const glint=exp(-(((r*sin(u)+.31)/.115)**2+((r*cos(u)-.33)/.13)**2));
   const tone=hue([132,184,65],[58,83,30],ease(.51,1,r));
   return hue(hue([23,25,23],tone,ease(.489,.55,r)),shine,glint);
 },2,false));
 const eggMouth=ribbon((u,t)=>{
   const q=2*u-1,x=q*83,y=636+20*q*q+(t-.5)*17*(1-q*q);
   return [x,y,eggshell(x,y)+4]
 },[118,57,22]);
 function eggAt(view,x,y,z,size,yaw=0,roll=0,blink=false){
   const mat=part(view,x,y,z,yaw,0,roll);
   for(let j=0;j<12;j++)if(j%4!==3)mat[j]*=size;
   const local=part(mat,0,-450,0);
   draw(local,egg);draw(local,eggMouth);
   for(let i=0;i<2;i++){
     if(!blink)draw(local,eggEyes[i]);
     else draw(local,ribbon((u,t)=>{
       const x=(i*2-1)*127+(u-.5)*92,y=712+12*(2*u-1)**2+(t-.5)*18;
       return [x,y,eggshell(x,y)+3]
     },coffee));
   }
 }
 function pivot(parent,x,y,z,a,b,c){
   return part(part(parent,x,y,z,a,b,c),-x,-y,-z);
 }
 function render(p){
   rgba.fill(0);depth.fill(-100);
   let cam=T(p.shift||0,p.lift||0,0,0,p.camera||.038);
   if(p.onlyEgg)eggAt(cam,0,450*(p.eggSize||1),0,p.eggSize||1,p.yaw,p.roll||0,p.blink);
   else{
     if(p.roll)cam=pivot(cam,0,414,0,0,0,p.roll);
   const feet=part(cam,0,0,0,p.yaw);
   if(p.wide<1||p.shrink)for(let j=0;j<12;j+=4){feet[j]*=p.shrink?1-p.shrink*.23:p.wide;feet[j+2]*=p.shrink?1:p.deep}
     const body=pivot(feet,0,192,0,0,p.lean,p.sway);
     for(let k=0;k<12;k+=4){body[k]*=p.wide<1?1:p.wide;body[k+1]*=p.tall;body[k+2]*=p.wide<1?1:p.deep}
     body[7]-=p.sit*83;
     const head=pivot(body,0,522,0,p.look,p.nod,p.tilt);
     const arms=[],legs=[];
     for(const s of [-1,1]){
       const i=s>0?1:0;
       const ar=pivot(body,s*239,466,-4,-s*p.reach[i],0,s*p.arms[i]);
       if(p.shrink)for(let j=0;j<12;j+=4)ar[j+3]-=ar[j]*s*212*p.shrink;
       arms.push(ar);
       const leg=pivot(feet,s*136,135,0,0,p.kick[i]*.81-p.sit*1.05,s*.05*p.sit);
       leg[7]+=p.step[i]-p.sit*10+(p.shrink||0)*143;
       legs.push(leg)
     }
     skin(figure,body,head,arms,legs,p.lift?1:0,p.grip,p.meal);
     const fold=p.meal?p.meal.fold:0;
     if(fold<.345)face(head,p.gx,p.gy,p.blink,p.open,p.joy);
     if(fold>0){
       const grow=ease(.09,.62,fold),m=.44+.68*grow,center=430+74*grow;
       const mat=part(cam,0,center,0,0);
       for(let i=0;i<12;i++)if(i%4!==3)mat[i]*=m;
       if(fold<.345)draw(part(mat,0,-450,0),egg);
       else eggAt(cam,0,center,0,m,0,0,true);
     }
     if(p.egg)eggAt(feet,...p.egg);
   }
   return {rgba,width:W,height:H,origin:[W/2,1280*U],unit:900*U};
 }
 module.exports={buffer,render};
