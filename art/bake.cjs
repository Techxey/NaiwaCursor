// Offline 3-D renderer. Only this development step needs Node and sharp.
const sharp=require("sharp"),fs=require("node:fs"),path=require("node:path");
const {render,buffer}=require('./model'),{clips,pose}=require('./poses');
const temp=process.env.TEMP, quality=0.44;
buffer(quality);
const ints=(...values)=>{const b=Buffer.alloc(values.length*4);values.forEach((v,i)=>b.writeInt32LE(v,i*4));return b};
async function paint(key,t){
 const {width:w,height:h,unit,rgba,origin}=render(pose(key,t));
 let a=w,b=h,l=0,r=0;
 for(let y=0;y<h;y++){
   let left=0,right=w-1,z=y*w*4+3;
   while(left<w&&!rgba[z+4*left])left++;
   if(left===w)continue;
   while(right>0&&!rgba[z+4*right])right--;
   a=Math.min(a,left);b=Math.min(b,y);r=Math.max(r,right);l=Math.max(l,y)
 }
 if(a<2||b<2||r>=w-2||l>=h-2)console.warn('Frame touches border:',key,t.toFixed(2),a,b,r,l);
 a-=2;b-=2;r+=2;l+=2;
 const width=Math.round((r-a+1)/2),height=Math.round((l-b+1)/2);
 const png=await sharp(Buffer.from(rgba.buffer),{raw:{width:w,height:h,channels:4}}).extract({left:a,top:b,width:r-a+1,height:l-b+1}).resize(width,height,{fit:'fill'}).png({adaptiveFiltering:true,compressionLevel:4}).toBuffer();
 return {png,width,height,dx:a-origin[0],dy:b-origin[1],unit:Math.round(unit)}
}
const samples={idle:.17,walk:.17,run:.03,stop:.26,turn:.43,click:.30,right:.44,clap:.29,pull:.03,pedal:.06,laugh:.35,dizzy:.51,trip:.52,change:.5,wall:.16,peek:.17,look:.75,pat:.51,sit:.22,hug:.67,sleep:.51,wake:.41,chase:.08,bump:.31,watch:.34,pillow:.45,egg:.12,ready:.5,hop:.41};
async function main(){
 const list=[],parts=[Buffer.from("NAI2"),ints(Object.keys(clips).length)];let idx=0,count=0;
 for(const [key,n] of Object.entries(clips)){
   const name=Buffer.from(key);parts.push(ints(name.length),name,ints(n));
   const chosen=Math.round((samples[key]??.46)*(n-1));
   for(let i=0;i<n;i++){
     const pick=chosen===i;
     if(process.argv.includes('--draft')&&!pick)continue;
     const res=await paint(key,i/n);
     const {dx,dy,unit,png,width,height}=res;
     parts.push(ints(dx,dy,unit,png.length),png);count++;
     if(pick){
       const left=(idx%6)*222,top=Math.floor(idx/6)*226;
       const img=await sharp(png).resize(202,195,{fit:"inside",withoutEnlargement:true}).png().toBuffer({resolveWithObject:true});
       list.push({input:img.data,left:left+Math.round(111-img.info.width/2),top:top+202-img.info.height});
       list.push({input:Buffer.from('<svg width="222" height="22"><text font-size="15" x="111" y="16" font-family="Segoe UI" text-anchor="middle" fill="#233f42">'+key+'</text></svg>'),left,top:top+203});idx++;
     }
     if(key==='idle'&&i===chosen){
       const icons=await Promise.all([16,24,32,48,64,128].map(async size=>sharp(png).resize(size,size,{fit:'contain',background:'#00000000'}).png().toBuffer()));
       const h=Buffer.alloc(6+16*icons.length);h.writeUInt16LE(1,2);h.writeUInt16LE(icons.length,4);let off=h.length;
       icons.forEach((ico,j)=>{const k=6+16*j;h[k]=h[k+1]=[16,24,32,48,64,128][j];h.writeUInt16LE(1,k+4);h.writeUInt16LE(32,k+6);h.writeUInt32LE(ico.length,k+8);h.writeUInt32LE(off,k+12);off+=ico.length});
       fs.writeFileSync(path.join(__dirname,'frog.ico'),Buffer.concat([h,...icons]))
     }
   }
 }
 await sharp({create:{width:1332,height:226*Math.ceil(idx/6),channels:4,background:'#DFEFEB'}}).composite(list).png().toFile(path.join(temp,'poses.png'));
 if(!process.argv.includes('--draft'))fs.writeFileSync(path.join(__dirname,'poses.pak'),Buffer.concat(parts));
 console.log('Frames:',count);
}
main().catch(e=>{console.error(e);process.exitCode=1});
