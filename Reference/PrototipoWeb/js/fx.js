// Pecio — sombreadores, recorte de la vitrina, agua y postproceso (tilt-shift de estudio)
import * as THREE from 'three';

export const U = {
  uTime: { value: 0 },
  uCaus: { value: 1 },
  uNight: { value: 0 },
  uDeep: { value: new THREE.Color('#0b4560') },
};
export const DEEP_BASE = new THREE.Color().setRGB(0.004, 0.05, 0.085);

// Cuatro planos que recortan el mundo alrededor del barco: la "vitrina viajera"
export const clipPlanes = [
  new THREE.Plane(new THREE.Vector3(1, 0, 0), 0),
  new THREE.Plane(new THREE.Vector3(-1, 0, 0), 0),
  new THREE.Plane(new THREE.Vector3(0, 0, 1), 0),
  new THREE.Plane(new THREE.Vector3(0, 0, -1), 0),
];
export function setClip(cx, cz, h) {
  clipPlanes[0].constant = -(cx - h);
  clipPlanes[1].constant = cx + h;
  clipPlanes[2].constant = -(cz - h);
  clipPlanes[3].constant = cz + h;
}

export const waveJS = (x, z, t) =>
  0.05 * Math.sin(x * 0.9 + t * 1.3) + 0.04 * Math.sin(z * 1.1 - t * 1.1) + 0.025 * Math.sin((x + z) * 1.7 + t * 2.1);
const WAVE_GLSL = `float wave(vec2 p,float t){return 0.05*sin(p.x*0.9+t*1.3)+0.04*sin(p.y*1.1-t*1.1)+0.025*sin((p.x+p.y)*1.7+t*2.1);}`;

const CAUSTIC_GLSL = `
float caustic(vec2 p,float t){
  vec2 q=mod(p*0.2*6.28318,6.28318)-250.0; vec2 i=q; float c=1.0; float inten=0.005;
  for(int n=0;n<4;n++){float tt=t*0.45*(1.0-(3.5/float(n+1)));
    i=q+vec2(cos(tt-i.x)+sin(tt+i.y),sin(tt-i.y)+cos(tt+i.x));
    c+=1.0/length(vec2(q.x/(sin(i.x+tt)/inten),q.y/(cos(i.y+tt)/inten)));}
  c/=4.0; c=1.17-pow(c,1.4); return clamp(pow(abs(c),8.0),0.0,1.6);
}`;

// Parche "bajo el agua": cáusticas + absorción por profundidad + recorte
export function uw(mat, o = {}) {
  if (o.clip !== false) { mat.clippingPlanes = clipPlanes; mat.clipShadows = true; }
  const vtx = o.vtx || '';
  const caus = (o.caus ?? 1).toFixed(2);
  const key = 'uw' + caus + '|' + vtx;
  mat.onBeforeCompile = (sh) => {
    sh.uniforms.uTime = U.uTime; sh.uniforms.uCaus = U.uCaus; sh.uniforms.uDeep = U.uDeep; sh.uniforms.uNight = U.uNight;
    sh.vertexShader = sh.vertexShader
      .replace('#include <common>', '#include <common>\nvarying vec3 vUW;\nuniform float uTime;')
      .replace('#include <begin_vertex>', '#include <begin_vertex>\n' + vtx)
      .replace('#include <project_vertex>', `#include <project_vertex>
        vec4 uwp=vec4(transformed,1.0);
        #ifdef USE_INSTANCING
        uwp=instanceMatrix*uwp;
        #endif
        vUW=(modelMatrix*uwp).xyz;`);
    sh.fragmentShader = sh.fragmentShader
      .replace('#include <common>', '#include <common>\nvarying vec3 vUW;\nuniform float uTime,uCaus,uNight;\nuniform vec3 uDeep;\n' + CAUSTIC_GLSL)
      .replace('#include <fog_fragment>', `#include <fog_fragment>
        if(vUW.y<0.03){
          float uwd=max(0.0,-vUW.y);
          gl_FragColor.rgb*=mix(vec3(1.0),vec3(0.12,0.56,0.8),1.0-exp(-uwd*0.32));
          float cz=caustic(vUW.xz,uTime);
          gl_FragColor.rgb+=cz*vec3(0.62,1.0,0.92)*0.36*${caus}*uCaus*exp(-uwd*0.14)*smoothstep(0.0,0.5,uwd);
          float k=1.0-exp(-uwd*0.11);
          gl_FragColor.rgb=mix(gl_FragColor.rgb,uDeep,k*0.88);
        }`);
  };
  mat.customProgramCacheKey = () => key;
  return mat;
}

// Superficie del agua: transparente, olas en coordenadas de mundo, espuma en la orilla, destellos
export function waterSurface(hTex, WIN) {
  const geo = new THREE.PlaneGeometry(WIN, WIN, 110, 110); geo.rotateX(-Math.PI / 2);
  const mat = new THREE.ShaderMaterial({
    uniforms: {
      uTime: U.uTime, uNight: U.uNight, uH: { value: hTex }, uWin: { value: WIN },
      uDeep: { value: new THREE.Color().setRGB(0.004, 0.06, 0.1) }, uShallow: { value: new THREE.Color().setRGB(0.04, 0.44, 0.58) },
      uSun: { value: new THREE.Vector3(-0.45, 0.8, 0.35).normalize() }, uSunCol: { value: new THREE.Color('#fff4e0') },
      uView: { value: new THREE.Vector3(0, 1, 0) }, uBright: { value: 1 },
    },
    vertexShader: `uniform float uTime; varying vec3 vW; varying vec3 vN; varying vec2 vUv;
      ${WAVE_GLSL}
      void main(){ vec4 w=modelMatrix*vec4(position,1.0); float e=0.12; float h=wave(w.xz,uTime);
        float hx=wave(w.xz+vec2(e,0.0),uTime), hz=wave(w.xz+vec2(0.0,e),uTime);
        w.y+=h; vN=normalize(vec3(-(hx-h)/e*2.0,1.0,-(hz-h)/e*2.0)); vW=w.xyz; vUv=uv;
        gl_Position=projectionMatrix*viewMatrix*w; }`,
    fragmentShader: `uniform sampler2D uH; uniform vec3 uDeep,uShallow,uSun,uSunCol,uView; uniform float uTime,uNight,uBright,uWin;
      varying vec3 vW; varying vec3 vN; varying vec2 vUv;
      float hAt(vec2 p){return texture2D(uH,(p+120.5)/241.0).r*38.0-34.0;}
      float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
      void main(){
        float d=max(0.0,vW.y-hAt(vW.xz));
        vec3 N=normalize(vN); vec3 V=normalize(uView);
        float fres=pow(1.0-max(dot(N,V),0.0),4.0);
        vec3 col=mix(uShallow,uDeep,smoothstep(0.5,10.0,d))*uBright;
        float a=mix(0.02,0.24,smoothstep(1.5,12.0,d));
        vec3 H=normalize(uSun+V); float sp=pow(max(dot(N,H),0.0),900.0)*0.9*step(0.72,hash(floor(vW.xz*14.0)+floor(uTime*3.0)));
        vec2 cell=floor(vW.xz*5.0); float r=hash(cell);
        float tw=step(0.986,r)*pow(max(0.0,sin(uTime*2.4+r*60.0)),10.0);
        float foam=smoothstep(0.6,0.0,d)*(0.55+0.45*sin(d*26.0-uTime*2.4+hash(floor(vW.xz*3.0))*6.0));
        foam=clamp(foam,0.0,1.0)*step(0.001,d+0.001);
        vec2 e=min(vUv,1.0-vUv)*uWin; float rim=smoothstep(0.12,0.0,min(e.x,e.y));
        vec3 c=col+uSunCol*(sp+tw*1.4)*uBright+vec3(0.25,1.0,0.85)*tw*uNight*1.5;
        c=mix(c,vec3(0.96)*max(uBright,0.35),foam*0.85);
        c+=rim*0.55*max(uBright,0.4);
        float alpha=clamp(a+fres*0.22+sp*0.5+foam*0.85+rim*0.6+tw*0.7,0.0,1.0);
        gl_FragColor=vec4(c,alpha);
      }`,
    transparent: true, depthWrite: false,
  });
  const m = new THREE.Mesh(geo, mat); m.renderOrder = 4; m.frustumCulled = false;
  return m;
}

// Paredes del bloque de agua (la resina cortada)
export function waterWallMat() {
  return new THREE.ShaderMaterial({
    uniforms: { uTime: U.uTime, uBright: { value: 1 }, uDeep: { value: new THREE.Color().setRGB(0.003, 0.04, 0.075) }, uShallow: { value: new THREE.Color().setRGB(0.07, 0.5, 0.62) } },
    vertexShader: `attribute float aD; attribute float aU; varying float vD; varying float vU; varying float vY;
      void main(){vD=aD;vU=aU;vY=position.y;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.0);}`,
    fragmentShader: `uniform float uTime,uBright; uniform vec3 uDeep,uShallow; varying float vD; varying float vU; varying float vY;
      void main(){
        float t=clamp(-vY/12.5,0.0,1.0);
        vec3 col=mix(uShallow*0.8,uDeep*0.6,pow(t,0.6))*uBright;
        float a=mix(0.08,0.62,pow(t,0.75))*(gl_FrontFacing?1.0:0.45);
        float top=smoothstep(0.08,0.0,vD);
        float edge=smoothstep(0.02,0.0,min(vU,1.0-vU));
        float ray=pow(0.5+0.5*sin(vU*46.0+sin(vU*13.0+uTime*0.35)*3.0),8.0)*(1.0-t)*0.18;
        col+=vec3(0.9,1.0,1.0)*(top*0.9+edge*0.45+ray)*max(uBright,0.35);
        a=max(a,top*0.85); a=max(a,edge*0.55);
        gl_FragColor=vec4(col,a);
      }`,
    transparent: true, depthWrite: false, side: THREE.DoubleSide,
  });
}

// Entorno de estudio (softboxes) para reflejos de latón, oro y laca
export function makeEnv(renderer, gain = 1) {
  const pm = new THREE.PMREMGenerator(renderer);
  const sc = new THREE.Scene();
  const geo = new THREE.SphereGeometry(20, 32, 16);
  const col = []; const p = geo.attributes.position;
  const lo = new THREE.Color('#15120f').multiplyScalar(gain), hi = new THREE.Color('#4a4640').multiplyScalar(gain);
  for (let i = 0; i < p.count; i++) { const c = lo.clone().lerp(hi, (p.getY(i) / 20 + 1) / 2); col.push(c.r, c.g, c.b); }
  geo.setAttribute('color', new THREE.Float32BufferAttribute(col, 3));
  sc.add(new THREE.Mesh(geo, new THREE.MeshBasicMaterial({ vertexColors: true, side: THREE.BackSide })));
  const panel = (w, h, x, y, z, i) => {
    const m = new THREE.Mesh(new THREE.PlaneGeometry(w, h), new THREE.MeshBasicMaterial({ color: new THREE.Color(i, i * 0.97, i * 0.92), side: THREE.DoubleSide }));
    m.position.set(x, y, z); m.lookAt(0, 0, 0); sc.add(m);
  };
  panel(9, 5, -10, 14, 6, 1.6 * gain); panel(8, 4, 12, 8, -8, 0.6 * gain); panel(22, 1.5, 0, 19, 0, 0.8 * gain);
  const t = pm.fromScene(sc, 0.04).texture; pm.dispose();
  return t;
}

// Postproceso: escena HDR -> desenfoque tilt-shift separable -> tonemapping, viñeta, grano
export class Post {
  constructor(r) {
    this.r = r;
    const o = { type: THREE.HalfFloatType };
    this.rtS = new THREE.WebGLRenderTarget(4, 4, { ...o, samples: 4 });
    this.rtA = new THREE.WebGLRenderTarget(4, 4, o);
    this.rtB = new THREE.WebGLRenderTarget(4, 4, o);
    this.cam = new THREE.OrthographicCamera(-1, 1, 1, -1, 0, 1);
    this.scene = new THREE.Scene();
    this.quad = new THREE.Mesh(new THREE.PlaneGeometry(2, 2)); this.quad.frustumCulled = false; this.scene.add(this.quad);
    const vs = `varying vec2 vUv;void main(){vUv=uv;gl_Position=vec4(position.xy,0.0,1.0);}`;
    this.blur = new THREE.ShaderMaterial({
      uniforms: { tDiffuse: { value: null }, uDir: { value: new THREE.Vector2() }, uRes: { value: new THREE.Vector2(1, 1) }, uFocus: { value: 0.5 }, uBand: { value: 0.13 }, uMax: { value: 7 } },
      vertexShader: vs,
      fragmentShader: `uniform sampler2D tDiffuse; uniform vec2 uDir,uRes; uniform float uFocus,uBand,uMax; varying vec2 vUv;
        void main(){ float d=abs(vUv.y-uFocus); float r=smoothstep(uBand,uBand+0.38,d)*uMax;
          vec4 s=vec4(0.0); float tw=0.0;
          for(int i=-5;i<=5;i++){float fi=float(i); float w=exp(-fi*fi/12.0); s+=texture2D(tDiffuse,vUv+uDir*fi*r/5.0/uRes)*w; tw+=w;}
          gl_FragColor=s/tw; }`,
      depthTest: false, depthWrite: false,
    });
    this.fin = new THREE.ShaderMaterial({
      uniforms: { tDiffuse: { value: null }, uTime: { value: 0 }, uExposure: { value: 1 }, uVig: { value: 0.9 }, uDanger: { value: 0 }, uRes: { value: new THREE.Vector2(1, 1) } },
      vertexShader: vs,
      fragmentShader: `uniform sampler2D tDiffuse; uniform float uTime,uExposure,uVig,uDanger; uniform vec2 uRes; varying vec2 vUv;
        vec3 aces(vec3 x){return clamp((x*(2.51*x+0.03))/(x*(2.43*x+0.59)+0.14),0.0,1.0);}
        void main(){ vec3 c=texture2D(tDiffuse,vUv).rgb*uExposure; c=aces(c); c=pow(c,vec3(1.0/2.2));
          float l=dot(c,vec3(0.299,0.587,0.114)); c=mix(vec3(l),c,1.1);
          vec2 q=vUv-0.5; c*=1.0-dot(q,q)*uVig;
          c=mix(c,c*vec3(1.0,0.32,0.28),uDanger*smoothstep(0.15,0.75,length(q)));
          float g=fract(sin(dot(vUv*uRes+fract(uTime)*91.0,vec2(12.9898,78.233)))*43758.5453); c+=(g-0.5)*0.022;
          gl_FragColor=vec4(c,1.0); }`,
      depthTest: false, depthWrite: false,
    });
  }
  setSize(w, h) {
    this.rtS.setSize(w, h); this.rtA.setSize(w, h); this.rtB.setSize(w, h);
    this.blur.uniforms.uRes.value.set(w, h); this.fin.uniforms.uRes.value.set(w, h);
  }
  render(scene, camera) {
    const r = this.r;
    r.setRenderTarget(this.rtS); r.render(scene, camera);
    this.quad.material = this.blur;
    this.blur.uniforms.tDiffuse.value = this.rtS.texture; this.blur.uniforms.uDir.value.set(1, 0);
    r.setRenderTarget(this.rtA); r.render(this.scene, this.cam);
    this.blur.uniforms.tDiffuse.value = this.rtA.texture; this.blur.uniforms.uDir.value.set(0, 1);
    r.setRenderTarget(this.rtB); r.render(this.scene, this.cam);
    this.quad.material = this.fin; this.fin.uniforms.tDiffuse.value = this.rtB.texture;
    r.setRenderTarget(null); r.render(this.scene, this.cam);
  }
}
