// Original vector artwork for Minh's phone. Run with Node + @resvg/resvg-js and the Unity project path.
const fs=require("fs"), path=require("path"), {Resvg}=require("@resvg/resvg-js");
const out=path.join(process.argv[2]||path.resolve(__dirname,'../..'),"Assets/TheHucer/Resources/PhoneReading");
fs.mkdirSync(out,{recursive:true});
function draw(id,body,w=48,h=48){
  let svg='<svg xmlns="http://www.w3.org/2000/svg" width="'+w*3+'" height="'+h*3+'" viewBox="0 0 '+w+' '+h+'">'+body+'</svg>';
  fs.writeFileSync(path.join(out,id+'.png'),new Resvg(svg).render().asPng());
}
const line=(d,col='white',size=2.3)=>'<path d="'+d+'" stroke="'+col+'" stroke-width="'+size+'" stroke-linecap="round" stroke-linejoin="round" fill="none"/>';
const fill=(d,c)=>'<path d="'+d+'" fill="'+c+'"/>';
const dot=(x,y,r,col)=>'<circle cx="'+x+'" cy="'+y+'" r="'+r+'" fill="'+col+'"/>';
const dark='#242628', soft='#c1c6cb';
draw('back',line('M30 9L15 24L30 39','white',3.8));
draw('comment',line('M41 22a17 16 0 1 0-31 10l-2 9 10-4q23 5 23-15Z',soft,3));
const thumb='M11 22H5V41H11ZM15 22L22 16L26 6Q32 5 31 13L29 20H40Q44 21 42 26L38 38Q36 42 32 42H22L15 40Z';
draw('thumb',line(thumb,soft,2.6));
draw('liked',dot(24,24,24,'#2685fa')+'<g transform="translate(5,4) scale(.8)">'+fill(thumb,'white')+'</g>');
draw('love',dot(24,24,24,'#f03657')+fill('M24 39L10 25C1 12 16 5 24 15C32 5 47 12 38 25Z','white'));
draw('world',dot(24,24,20,soft)+fill('M8 17L13 19L15 24L21 23L25 28L22 32L20 40L17 36L16 29L12 23L7 22ZM12 12L21 6L28 8L26 11L22 13L21 18L16 14ZM27 21L29 17L39 15L42 23L38 24L34 22L35 27L30 35L27 28L23 27Z',dark));
draw('home',line('M5 22L24 6L43 22M10 20V41H20V29H28V41H38V20','#99caff',3.2));
draw('lock',line('M14 21V15Q14 4 24 4T34 15V21','#525c67',4)+fill('M8 20H40V42H8Z','#525c67'));
const pairs=[['#f8cbe1','#f19535'],['#cfe8ff','#f8f9ee'],['#fff2cd','#88c44b'],['#d3d2ff','#e76062'],['#d8ebc2','#f1bd53'],['#ffe1cc','#64b49c'],['#fce1b1','#ad826a'],['#bceff5','#ea9e83'],['#e8d4fc','#ffe264']];
for(let i=0;i<pairs.length;i++){
 const [bg,skin]=pairs[i];
 const ears=i%3===0?fill('M10 19L8 6L20 13H28L40 6L38 20Z',skin):i%3===1?dot(13,14,7,skin)+dot(35,14,7,skin):fill('M22 16Q20 2 10 5Q11 15 22 16M23 17Q25 1 38 4Q37 17 23 17','#327f47');
 const eyes=i%2?dot(17,23,2.2,dark)+dot(31,23,2.2,dark)+dot(14,27,2,'#f59087')+dot(34,27,2,'#f59087'):
 fill('M6 19H21L24 21L27 19H42L39 27Q33 32 28 26L26 23H22L20 26Q15 32 9 27Z','#1c2026')+line('M11 21H16M30 21H35','#a0b7c8',1.4);
 draw('avatar'+i,dot(24,24,24,bg)+ears+dot(24,26,16,skin)+dot(24,32,7,'#fff4dc')+eyes+line('M21 32Q24 35 27 32',dark,1.6)+dot(24,29,1.6,dark));
}
draw('gradient','<defs><linearGradient id="g" x2="1" y2="1"><stop stop-color="#128f8f"/><stop offset=".44" stop-color="#056fa2"/><stop offset="1" stop-color="#172353"/></linearGradient></defs><rect width="420" height="220" fill="url(#g)"/>',420,220);

