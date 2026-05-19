import { useState, useEffect, useCallback } from "react";

// En producción, cambiá esto a tu dominio: https://tu-dominio.com/api
const API = import.meta.env.VITE_API_URL || "/api";
async function apiFetch(path, opts = {}, token = null) {
  const headers = { "Content-Type": "application/json" };
  if (token) headers["Authorization"] = `Bearer ${token}`;
  const res = await fetch(`${API}${path}`, { ...opts, headers });
  const data = await res.json().catch(() => ({}));
  if (!res.ok) throw new Error(data.error || "Error");
  return data;
}

const css = `
  @import url('https://fonts.googleapis.com/css2?family=Bebas+Neue&family=DM+Sans:wght@300;400;500;600;700&display=swap');
  :root{--gold:#F5C842;--green:#1A6B3C;--green2:#0F4A28;--dark:#0A0E14;--dark2:#121820;--dark3:#1C2430;--white:#F0F4F8;--muted:#8899AA;--red:#E63946;--blue:#2D6BE4;--orange:#F4A418;--radius:12px;}
  *{box-sizing:border-box;margin:0;padding:0;}
  body{background:var(--dark);color:var(--white);font-family:'DM Sans',sans-serif;min-height:100vh;}
  .app{display:flex;flex-direction:column;min-height:100vh;}
  .nav{background:var(--dark2);border-bottom:2px solid var(--gold);padding:0 24px;height:64px;display:flex;align-items:center;justify-content:space-between;position:sticky;top:0;z-index:100;}
  .nav-logo{font-family:'Bebas Neue',sans-serif;font-size:26px;color:var(--gold);letter-spacing:3px;}
  .nav-logo span{color:var(--white);}
  .nav-actions{display:flex;gap:12px;align-items:center;flex-wrap:wrap;}
  .main{flex:1;padding:24px;max-width:1200px;margin:0 auto;width:100%;}
  .btn{padding:10px 20px;border:none;border-radius:8px;cursor:pointer;font-family:'DM Sans',sans-serif;font-weight:600;font-size:14px;transition:all .2s;display:inline-flex;align-items:center;gap:6px;}
  .btn-gold{background:var(--gold);color:var(--dark);}
  .btn-gold:hover{background:#e0b530;transform:translateY(-1px);}
  .btn-green{background:var(--green);color:white;}
  .btn-green:hover{background:#1d7a45;}
  .btn-ghost{background:transparent;color:var(--muted);border:1px solid var(--dark3);}
  .btn-ghost:hover{border-color:var(--gold);color:var(--gold);}
  .btn-red{background:var(--red);color:white;}
  .btn-red:hover{background:#c0303b;}
  .btn-orange{background:var(--orange);color:var(--dark);}
  .btn-blue{background:var(--blue);color:white;}
  .btn-sm{padding:6px 12px;font-size:12px;}
  .btn-lg{padding:14px 28px;font-size:16px;}
  .btn:disabled{opacity:.5;cursor:not-allowed;transform:none!important;}
  .card{background:var(--dark2);border:1px solid var(--dark3);border-radius:var(--radius);padding:20px;}
  .tabs{display:flex;gap:4px;background:var(--dark2);border-radius:10px;padding:4px;margin-bottom:24px;flex-wrap:wrap;}
  .tab{padding:8px 16px;border-radius:8px;cursor:pointer;font-size:13px;font-weight:600;color:var(--muted);transition:all .2s;border:none;background:transparent;font-family:'DM Sans',sans-serif;}
  .tab.active{background:var(--gold);color:var(--dark);}
  .tab:hover:not(.active){color:var(--white);}
  .match-card{background:var(--dark2);border:1px solid var(--dark3);border-radius:var(--radius);padding:16px 20px;margin-bottom:12px;transition:all .2s;}
  .match-card.predicted{border-left:3px solid var(--gold);}
  .match-card.finished{opacity:.88;}
  .match-card.locked{border-left:3px solid var(--red);}
  .match-card.suspended{border-left:3px solid var(--orange);opacity:.7;}
  .match-card.pending{border-left:3px solid var(--orange);}
  .match-teams{display:grid;grid-template-columns:1fr auto 1fr;align-items:center;gap:12px;}
  .team-side{display:flex;flex-direction:column;gap:4px;}
  .team-side.home{text-align:right;align-items:flex-end;}
  .team-flag{font-size:28px;line-height:1;}
  .team-name{font-size:13px;font-weight:600;}
  .team-code{font-size:11px;color:var(--muted);}
  .score-center{text-align:center;}
  .score-display{font-family:'Bebas Neue',sans-serif;font-size:32px;color:var(--gold);letter-spacing:4px;}
  .score-vs{font-size:18px;color:var(--muted);font-family:'Bebas Neue',sans-serif;}
  .status-badge{display:inline-block;padding:2px 8px;border-radius:4px;font-size:10px;font-weight:700;letter-spacing:1px;text-transform:uppercase;}
  .status-SCHEDULED{background:var(--dark3);color:var(--muted);}
  .status-LIVE{background:var(--red);color:white;animation:pulse 1.5s infinite;}
  .status-FINISHED{background:var(--green2);color:var(--gold);}
  .status-SUSPENDED{background:rgba(244,164,24,.15);color:var(--orange);}
  .status-POSTPONED{background:rgba(244,164,24,.15);color:var(--orange);}
  @keyframes pulse{0%,100%{opacity:1;}50%{opacity:.7;}}
  .pred-row{display:flex;align-items:center;gap:8px;margin-top:12px;padding-top:12px;border-top:1px solid var(--dark3);flex-wrap:wrap;}
  .score-input{width:52px;height:40px;text-align:center;background:var(--dark3);border:1px solid #2D3A4A;color:var(--white);font-size:20px;font-family:'Bebas Neue',sans-serif;border-radius:8px;outline:none;}
  .score-input:focus{border-color:var(--gold);}
  .score-input:disabled{opacity:.5;cursor:not-allowed;}
  .score-sep{font-size:20px;color:var(--muted);font-weight:700;}
  .form-group{margin-bottom:16px;}
  .form-label{display:block;font-size:13px;color:var(--muted);margin-bottom:6px;font-weight:600;}
  .form-input{width:100%;padding:12px 14px;background:var(--dark3);border:1px solid #2D3A4A;color:var(--white);font-size:14px;font-family:'DM Sans',sans-serif;border-radius:8px;outline:none;transition:border-color .2s;}
  .form-input:focus{border-color:var(--gold);}
  .form-input-sm{padding:8px 10px;font-size:13px;}
  .form-error{color:var(--red);font-size:12px;margin-top:6px;}
  .page-header{margin-bottom:28px;}
  .page-title{font-family:'Bebas Neue',sans-serif;font-size:40px;color:var(--gold);}
  .page-sub{color:var(--muted);font-size:15px;margin-top:4px;}
  .groups-grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(280px,1fr));gap:16px;}
  .tourn-card{background:var(--dark2);border:1px solid var(--dark3);border-radius:var(--radius);padding:20px;cursor:pointer;transition:all .2s;}
  .tourn-card:hover{border-color:var(--gold);transform:translateY(-2px);}
  .tourn-code{font-family:'Bebas Neue',sans-serif;font-size:22px;color:var(--gold);letter-spacing:4px;}
  .tourn-name{font-size:18px;font-weight:700;margin-bottom:8px;}
  .overlay{position:fixed;inset:0;background:rgba(0,0,0,.78);display:flex;align-items:center;justify-content:center;z-index:200;padding:24px;}
  .modal{background:var(--dark2);border:1px solid var(--dark3);border-radius:16px;padding:32px;width:100%;max-width:560px;max-height:90vh;overflow-y:auto;}
  .modal-title{font-family:'Bebas Neue',sans-serif;font-size:28px;color:var(--gold);margin-bottom:20px;}
  .adv-btn{padding:6px 12px;border-radius:8px;cursor:pointer;font-size:12px;font-weight:600;border:2px solid var(--dark3);background:var(--dark3);color:var(--muted);transition:all .2s;font-family:'DM Sans',sans-serif;}
  .adv-btn.selected{border-color:var(--gold);background:rgba(245,200,66,.15);color:var(--gold);}
  .chip{display:inline-block;padding:3px 10px;border-radius:20px;font-size:11px;font-weight:700;background:var(--dark3);color:var(--muted);}
  .chip-gold{background:rgba(245,200,66,.15);color:var(--gold);}
  .chip-green{background:rgba(26,107,60,.3);color:#4CD98A;}
  .chip-red{background:rgba(230,57,70,.2);color:var(--red);}
  .chip-orange{background:rgba(244,164,24,.15);color:var(--orange);}
  .chip-blue{background:rgba(45,107,228,.2);color:#7EB8F7;}
  .lb-row{display:flex;align-items:center;gap:16px;padding:12px 16px;border-radius:10px;margin-bottom:8px;background:var(--dark2);border:1px solid var(--dark3);}
  .lb-row.me{border-color:var(--gold);}
  .lb-pos{font-family:'Bebas Neue',sans-serif;font-size:24px;color:var(--muted);width:36px;}
  .lb-pos.top1{color:#FFD700;}.lb-pos.top2{color:#C0C0C0;}.lb-pos.top3{color:#CD7F32;}
  .lb-avatar{width:40px;height:40px;border-radius:50%;overflow:hidden;background:var(--dark3);flex-shrink:0;}
  .lb-avatar img{width:100%;height:100%;}
  .lb-pts{font-family:'Bebas Neue',sans-serif;font-size:24px;color:var(--gold);}
  .badge{display:inline-block;padding:2px 8px;border-radius:20px;font-size:11px;font-weight:700;}
  .badge-gold{background:rgba(245,200,66,.15);color:var(--gold);}
  .badge-green{background:rgba(26,107,60,.3);color:#4CD98A;}
  .badge-red{background:rgba(230,57,70,.2);color:var(--red);}
  .badge-blue{background:rgba(45,107,228,.2);color:#7EB8F7;}
  .badge-orange{background:rgba(244,164,24,.15);color:var(--orange);}
  .badge-muted{background:var(--dark3);color:var(--muted);}
  .lock-info{display:inline-flex;align-items:center;gap:6px;background:rgba(230,57,70,.1);border:1px solid rgba(230,57,70,.3);border-radius:8px;padding:4px 10px;font-size:12px;color:var(--red);}
  .donate-banner{background:linear-gradient(135deg,#1a2f20,#0f1a14);border:1px solid var(--green);border-radius:12px;padding:20px 24px;display:flex;align-items:center;gap:16px;margin-bottom:24px;flex-wrap:wrap;}
  .donate-btn{background:linear-gradient(135deg,#009EE3,#0077b6);color:white;padding:10px 22px;border-radius:8px;font-weight:700;text-decoration:none;font-size:14px;display:inline-flex;align-items:center;gap:8px;white-space:nowrap;}
  .stat-card{background:var(--dark2);border:1px solid var(--dark3);border-radius:var(--radius);padding:20px;}
  .stat-row{display:flex;align-items:center;gap:12px;padding:10px 14px;background:var(--dark3);border-radius:8px;margin-bottom:8px;}
  .req-card{background:var(--dark2);border:1px solid var(--dark3);border-radius:10px;padding:14px 18px;margin-bottom:10px;display:flex;align-items:center;gap:14px;flex-wrap:wrap;}
  .toggle-wrap{display:flex;align-items:center;gap:10px;}
  .toggle{position:relative;width:48px;height:26px;border:none;border-radius:13px;cursor:pointer;transition:background .2s;flex-shrink:0;padding:0;}
  .toggle.on{background:var(--green);}
  .toggle.off{background:var(--dark3);}
  .toggle-knob{position:absolute;top:3px;width:20px;height:20px;border-radius:50%;background:white;transition:left .2s;}
  .toggle.on .toggle-knob{left:25px;}
  .toggle.off .toggle-knob{left:3px;}
  /* Help tooltip */
  .help-btn{background:var(--dark3);border:1px solid #2D3A4A;color:var(--muted);width:20px;height:20px;border-radius:50%;font-size:11px;font-weight:700;cursor:pointer;display:inline-flex;align-items:center;justify-content:center;flex-shrink:0;transition:all .2s;}
  .help-btn:hover{border-color:var(--gold);color:var(--gold);}
  .tooltip-box{background:var(--dark);border:1px solid var(--dark3);border-radius:10px;padding:14px 16px;font-size:13px;color:var(--muted);line-height:1.6;margin-top:8px;}
  .tooltip-box strong{color:var(--white);}
  .tooltip-box .ex{color:var(--gold);font-size:12px;}
  /* Admin match table */
  .admin-table{width:100%;border-collapse:collapse;font-size:13px;}
  .admin-table th{text-align:left;padding:8px 10px;font-size:11px;color:var(--muted);border-bottom:1px solid var(--dark3);font-weight:700;letter-spacing:.5px;white-space:nowrap;}
  .admin-table td{padding:8px 10px;border-bottom:1px solid rgba(28,36,48,.5);vertical-align:middle;}
  .admin-table tr:hover td{background:rgba(28,36,48,.6);}
  .points-row{display:flex;align-items:center;gap:8px;flex-wrap:wrap;}
  .pts-label{font-size:12px;color:var(--muted);min-width:120px;}
  .pts-input{width:56px;padding:6px 8px;background:var(--dark3);border:1px solid #2D3A4A;color:var(--white);font-size:14px;border-radius:6px;text-align:center;outline:none;}
  .pts-input:focus{border-color:var(--gold);}
  /* Group standings table */
  .standings-group{background:var(--dark2);border:1px solid var(--dark3);border-radius:var(--radius);overflow:hidden;margin-bottom:20px;}
  .standings-group-header{background:var(--green2);padding:10px 16px;font-family:'Bebas Neue',sans-serif;font-size:18px;color:var(--gold);letter-spacing:2px;}
  .standings-table{width:100%;border-collapse:collapse;font-size:13px;}
  .standings-table th{padding:8px 10px;text-align:center;font-size:10px;font-weight:700;color:var(--muted);letter-spacing:.5px;border-bottom:1px solid var(--dark3);}
  .standings-table th:first-child{text-align:left;padding-left:16px;}
  .standings-table td{padding:9px 10px;text-align:center;border-bottom:1px solid rgba(28,36,48,.4);}
  .standings-table td:first-child{text-align:left;padding-left:16px;}
  .standings-table tr:last-child td{border-bottom:none;}
  .standings-table tr:nth-child(-n+2) td:first-child{border-left:3px solid var(--green);}
  .standings-table tr:hover td{background:rgba(28,36,48,.5);}
  .standings-pts{font-family:'Bebas Neue',sans-serif;font-size:18px;color:var(--gold);}
  .standings-team{display:flex;align-items:center;gap:8px;}
  /* Teams gallery */
  .teams-grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(130px,1fr));gap:12px;}
  .team-card{background:var(--dark2);border:1px solid var(--dark3);border-radius:var(--radius);padding:16px 12px;text-align:center;display:flex;flex-direction:column;align-items:center;gap:8px;transition:all .2s;}
  .team-card:hover{border-color:var(--gold);transform:translateY(-2px);}
  .team-card-logo{width:52px;height:52px;display:flex;align-items:center;justify-content:center;}
  .team-card-name{font-size:12px;font-weight:600;line-height:1.3;}
  .team-card-code{font-family:'Bebas Neue',sans-serif;font-size:16px;color:var(--gold);letter-spacing:2px;}
  .team-card-group{font-size:10px;color:var(--muted);}
  /* Save bar sticky */
  .save-bar{position:sticky;top:64px;z-index:90;background:var(--dark2);border-bottom:2px solid var(--orange);padding:10px 16px;display:flex;align-items:center;gap:12;flex-wrap:wrap;gap:10px;margin-bottom:16px;}
  /* Tournament table modal */
  .tourn-table{width:100%;border-collapse:collapse;}
  .tourn-table th{padding:10px 14px;text-align:left;font-size:11px;font-weight:700;color:var(--muted);letter-spacing:.8px;border-bottom:2px solid var(--dark3);}
  .tourn-table th:last-child{text-align:right;}
  .tourn-table td{padding:11px 14px;border-bottom:1px solid rgba(28,36,48,.5);font-size:14px;}
  .tourn-table td:last-child{text-align:right;font-family:'Bebas Neue',sans-serif;font-size:22px;color:var(--gold);}
  .tourn-table tr:last-child td{border-bottom:none;}
  .tourn-table tr:hover td{background:rgba(28,36,48,.5);}
  .tourn-table tr.me td{background:rgba(245,200,66,.05);border-left:3px solid var(--gold);}
  .tourn-table .pos{font-family:'Bebas Neue',sans-serif;font-size:22px;min-width:36px;display:inline-block;text-align:center;}
  @media(max-width:640px){
    .main{padding:12px;}
    .match-teams{gap:4px;}
    .score-input{width:44px;height:38px;font-size:18px;}
    .groups-grid{grid-template-columns:1fr;}
    .nav-actions{gap:6px;}
    .donate-banner{flex-direction:column;text-align:center;}
    .admin-table{font-size:11px;}
    .teams-grid{grid-template-columns:repeat(auto-fill,minmax(100px,1fr));}
    .standings-table{font-size:11px;}
    .pred-row{gap:6px;}
    .modal{padding:20px 16px;}
    .page-title{font-size:30px;}
    .lb-row{gap:10px;padding:10px 12px;}
    .tourn-table td,.tourn-table th{padding:9px 10px;}
    .save-bar{top:56px;}
    .team-name{font-size:12px;}
  }
`;

const STAGE_ORDER = ["GROUP","R16","QF","CUARTOS","SF","3RD","FINAL"];
const STAGE_LABEL = {GROUP:"Grupos",R16:"16avos",QF:"8avos",CUARTOS:"Cuartos",SF:"Semis","3RD":"3° Puesto",FINAL:"Final"};
const STAGE_FULL = {GROUP:"Fase de Grupos",R16:"Dieciseisavos de Final (32 equipos)",QF:"Octavos de Final",CUARTOS:"Cuartos de Final",SF:"Semifinales","3RD":"3er Puesto",FINAL:"Gran Final"};
const LOCK_PRESETS = [{l:"15 min",v:15},{l:"1h",v:60},{l:"2h",v:120},{l:"6h",v:360},{l:"12h",v:720},{l:"1 día",v:1440},{l:"2 días",v:2880}];

function fmt(d){return new Date(d).toLocaleDateString("es-AR",{day:"2-digit",month:"short",hour:"2-digit",minute:"2-digit"});}
function fmtDate(d){return new Date(d).toLocaleDateString("es-AR",{day:"2-digit",month:"short",year:"numeric"});}
function fmtInput(d){return new Date(d).toISOString().slice(0,16);}
function fmtFechaLabel(iso){const[y,mo,da]=iso.split('-').map(Number);return new Date(y,mo-1,da).toLocaleDateString("es-AR",{weekday:"short",day:"2-digit",month:"short"});}
function fmtFechaFull(iso){const[y,mo,da]=iso.split('-').map(Number);return new Date(y,mo-1,da).toLocaleDateString("es-AR",{weekday:"long",day:"numeric",month:"long"});}

// ─── HELPERS ─────────────────────────────────────────────────────────────────
function Toggle({on,onChange}){return <button className={`toggle ${on?"on":"off"}`} onClick={()=>onChange(!on)}><div className="toggle-knob"/></button>;}

function HelpTooltip({text}){
  const [open,setOpen]=useState(false);
  return <span style={{position:"relative",display:"inline-flex",alignItems:"center"}}>
    <button className="help-btn" onClick={()=>setOpen(o=>!o)}>?</button>
    {open&&<div className="tooltip-box" style={{position:"absolute",top:"28px",left:0,width:280,zIndex:50}} dangerouslySetInnerHTML={{__html:text}}/>}
  </span>;
}

function DonateBanner({link}){
  const [hidden,setHidden]=useState(()=>sessionStorage.getItem("donate-hidden")==="1");
  if(hidden)return null;
  return <div className="donate-banner">
    <div style={{fontSize:28}}>☕</div>
    <div style={{flex:1,minWidth:200}}>
      <div style={{fontWeight:700,marginBottom:2}}>¿Te gusta el prode? Apoyá al desarrollador</div>
      <div style={{fontSize:13,color:"var(--muted)"}}>Si esta app te suma diversión, podés invitarme un café con Mercado Pago</div>
    </div>
    <a className="donate-btn" href={link||"#"} target="_blank" rel="noreferrer">💙 Donar con MercadoPago</a>
    <button className="btn btn-ghost btn-sm" onClick={()=>{setHidden(true);sessionStorage.setItem("donate-hidden","1");}}>✕</button>
  </div>;
}

// ─── POINTS EXPLANATION ───────────────────────────────────────────────────────
const PTS_HELP = {
  exact:`<strong>🎯 Resultado Exacto</strong><br/>Acertás los goles exactos de los 90 minutos.<br/><span class="ex">Ej: decís 2-1 y termina 2-1 → ¡máximos puntos!</span>`,
  result:`<strong>✓ Ganador / Empate (grupos)</strong><br/>Acertás quién gana o si empata, aunque los goles no sean exactos.<br/><span class="ex">Ej: decís 2-1 y termina 3-0 → igual acertaste que ganó el local.</span>`,
  ko:`<strong>🏆 Ganador en Eliminatorias</strong><br/>En las fases de 32vos en adelante, elegís qué equipo clasifica. Si empatan en 90', tu pronóstico de resultado indica el ganador.<br/><span class="ex">Ej: decís 1-1 y ganó el visitante → si elegiste visitante, sumás.</span>`,
};


// ─── TEAM LOGO ────────────────────────────────────────────────────────────────
function TeamLogo({team, size=32}) {
  const [imgErr, setImgErr] = useState(false);
  if (team?.logoUrl && !imgErr) {
    return <img src={team.logoUrl} alt={team?.code||""} width={size} height={size}
      style={{objectFit:"contain",filter:"drop-shadow(0 1px 3px rgba(0,0,0,.5))"}}
      onError={()=>setImgErr(true)}/>;
  }
  return <span style={{fontSize:size*0.85,lineHeight:1}}>{team?.flagEmoji||"❓"}</span>;
}

// ─── BRACKET MATCH SLOT (compact, read-only) ─────────────────────────────────
function BracketMatchSlot({match,pred,onSimulate}){
  const U=52;
  if(!match||(!match.homeTeam&&!match.awayTeam))
    return <div style={{height:U,background:"var(--dark3)",borderRadius:6,display:"flex",alignItems:"center",paddingLeft:8,fontSize:10,color:"var(--muted)",opacity:.4}}>TBD</div>;
  const fin=match.status==="FINISHED";
  const hw=match.winner==="HOME",aw=match.winner==="AWAY";
  const teamR=(team,score,won)=>(
    <div style={{display:"flex",alignItems:"center",gap:4,padding:"2px 6px",background:won?"rgba(245,200,66,.1)":"transparent",borderRadius:4}}>
      {team?<TeamLogo team={team} size={14}/>:<div style={{width:14}}/>}
      <span style={{fontSize:11,flex:1,fontWeight:won?700:400,color:won?"var(--gold)":team?"var(--white)":"var(--muted)",overflow:"hidden",textOverflow:"ellipsis",whiteSpace:"nowrap"}}>{team?.code||"TBD"}</span>
      {fin&&<span style={{fontSize:12,fontFamily:"'Bebas Neue',sans-serif",color:won?"var(--gold)":"var(--muted)"}}>{score??"-"}</span>}
    </div>
  );
  return(
    <div style={{height:U,background:"var(--dark2)",border:"1px solid var(--dark3)",borderRadius:6,overflow:"hidden",display:"flex",flexDirection:"column",justifyContent:"center",gap:1,position:"relative"}}>
      {teamR(match.homeTeam,match.homeScore,hw)}
      <div style={{height:1,background:"var(--dark3)",margin:"0 6px"}}/>
      {teamR(match.awayTeam,match.awayScore,aw)}
      {pred&&fin&&pred.points>0&&<div style={{position:"absolute",top:2,right:4,fontSize:9,color:"var(--gold)",fontWeight:700}}>+{pred.points}pts</div>}
      {onSimulate&&!fin&&match.status!=="SUSPENDED"&&<button onClick={()=>onSimulate(match.id)} style={{position:"absolute",top:2,right:4,background:"none",border:"none",cursor:"pointer",fontSize:9,color:"var(--orange)",padding:0,lineHeight:1}}>🎲</button>}
    </div>
  );
}

// ─── BRACKET VIEW (champion-league style tree) ────────────────────────────────
function BracketView({token,tournamentId,user,onSimulate,refreshTrigger}){
  const [koMatches,setKoMatches]=useState([]);
  const [preds,setPreds]=useState({});
  const [loading,setLoading]=useState(true);
  useEffect(()=>{
    (async()=>{
      setLoading(true);
      try{
        const all=await apiFetch("/matches");
        setKoMatches(all.filter(m=>m.stage!=="GROUP"));
        if(token&&tournamentId){
          const ps=await apiFetch(`/predictions?tournamentId=${tournamentId}`,{},token);
          const mp={};ps.forEach(p=>{mp[p.matchId]=p;});setPreds(mp);
        }
      }catch(e){}
      setLoading(false);
    })();
  },[token,tournamentId,refreshTrigger]);

  if(loading) return <div style={{padding:40,textAlign:"center",color:"var(--muted)"}}>Cargando bracket...</div>;

  const byStage=s=>koMatches.filter(m=>m.stage===s).sort((a,b)=>a.matchNumber-b.matchNumber);
  const U=52,STEP=56,CW=16,MW=170,LH=24;

  // Position of match j in round r (0=R16 … 4=FINAL)
  const mTop=(r,j)=>LH+j*Math.pow(2,r)*STEP+(Math.pow(2,r)-1)*STEP/2;
  const mCenter=(r,j)=>mTop(r,j)+U/2;

  const totalH=16*STEP+LH+8;
  const simProp=user?.isSuperUser?onSimulate:null;

  const STAGES=[
    {key:"R16",   label:"16AVOS"},
    {key:"QF",    label:"OCTAVOS"},
    {key:"CUARTOS",label:"CUARTOS"},
    {key:"SF",    label:"SEMIS"},
    {key:"FINAL", label:"FINAL"},
  ];
  const third=koMatches.find(m=>m.stage==="3RD");

  return(
    <div style={{overflowX:"auto",paddingBottom:16}}>
      <div style={{display:"flex",height:totalH,flexShrink:0}}>
        {STAGES.map(({key,label},ri)=>{
          const ms=byStage(key),np=Math.floor(ms.length/2),isLast=ri===STAGES.length-1;
          return(
            <div key={key} style={{display:"flex",flexShrink:0}}>
              <div style={{width:MW,flexShrink:0,position:"relative",height:totalH}}>
                <div style={{textAlign:"center",fontSize:9,fontWeight:700,color:"var(--muted)",height:LH,display:"flex",alignItems:"center",justifyContent:"center",letterSpacing:1}}>{label}</div>
                {ms.map((m,j)=>(
                  <div key={m.id} style={{position:"absolute",top:mTop(ri,j),left:4,right:4}}>
                    <BracketMatchSlot match={m} pred={preds[m.id]} onSimulate={simProp}/>
                  </div>
                ))}
              </div>
              {!isLast&&<div style={{width:CW,flexShrink:0,position:"relative",height:totalH}}>
                {Array.from({length:np},(_,k)=>{
                  const t=mCenter(ri,2*k),b=mCenter(ri,2*k+1);
                  return <div key={k} style={{position:"absolute",top:t,height:b-t,left:0,right:0,borderTop:"1px solid #2D3A4A",borderRight:"1px solid #2D3A4A",borderBottom:"1px solid #2D3A4A"}}/>;
                })}
              </div>}
            </div>
          );
        })}
      </div>
      {third&&<div style={{marginTop:16,paddingTop:12,borderTop:"1px solid var(--dark3)"}}>
        <div style={{fontSize:10,fontWeight:700,color:"var(--muted)",marginBottom:6,letterSpacing:1}}>3° PUESTO</div>
        <div style={{width:MW}}><BracketMatchSlot match={third} pred={preds[third.id]} onSimulate={simProp}/></div>
      </div>}
    </div>
  );
}

// ─── KO BRACKET CARD ─────────────────────────────────────────────────────────
function KOBracketCard({match,prediction,pendingPred,onPendingChange,lockMinutes,onSimulate}){
  const [home,setHome]=useState(pendingPred?.home??prediction?.predictedHomeScore??"");
  const [away,setAway]=useState(pendingPred?.away??prediction?.predictedAwayScore??"");
  const [winner,setWinner]=useState(pendingPred?.winner??prediction?.predictedWinner??"");
  const [locked,setLocked]=useState(false);

  useEffect(()=>{
    if(!match.scheduledAt||match.status==="FINISHED")return;
    const lt=new Date(match.scheduledAt).getTime()-(lockMinutes??60)*60000;
    const chk=()=>setLocked(Date.now()>=lt);chk();const iv=setInterval(chk,30000);return()=>clearInterval(iv);
  },[match.scheduledAt,match.status,lockMinutes]);

  useEffect(()=>{
    if(!onPendingChange||locked||match.status==="FINISHED")return;
    const h=parseInt(home),a=parseInt(away);
    if(!isNaN(h)&&!isNaN(a)&&home!==""){
      const dirty=h!==(prediction?.predictedHomeScore??-1)||a!==(prediction?.predictedAwayScore??-1)||(winner||null)!==(prediction?.predictedWinner??null);
      onPendingChange(match.id,dirty?{home:h,away:a,winner:winner||null}:null);
    }else onPendingChange(match.id,null);
  },[home,away,winner]);

  const finished=match.status==="FINISHED",suspended=match.status==="SUSPENDED";
  const isLocked=locked||finished||suspended;
  const canPred=onPendingChange&&!isLocked&&!suspended;
  const drawIn90=parseInt(home)===parseInt(away)&&home!=="";
  const isPending=pendingPred!=null;
  const pts=prediction?.pointsEarned,isPts=prediction?.isCalculated;
  const ht=match.homeTeam,at=match.awayTeam;

  const teamRow=(team,score,isWinner,inputVal,setInput,side)=>(
    <div style={{display:"flex",alignItems:"center",gap:10,padding:"10px 14px",background:finished&&isWinner?"rgba(26,107,60,.12)":"transparent",borderTop:"1px solid var(--dark3)"}}>
      {team?<TeamLogo team={team} size={32}/>:<div style={{width:32,height:32,borderRadius:"50%",background:"rgba(255,255,255,.06)",display:"flex",alignItems:"center",justifyContent:"center",fontSize:18,color:"var(--muted)"}}>?</div>}
      <div style={{flex:1,minWidth:0}}>
        <div style={{fontWeight:700,fontSize:13,whiteSpace:"nowrap",overflow:"hidden",textOverflow:"ellipsis",color:finished&&isWinner?"var(--gold)":"var(--white)"}}>{team?.name||"Por definir"}</div>
        <div style={{fontSize:10,color:"var(--muted)"}}>{team?.code||"—"}</div>
      </div>
      {finished?<span style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:28,color:isWinner?"var(--gold)":"var(--muted)",minWidth:24,textAlign:"right"}}>{score??0}</span>
        :canPred&&team?<input type="number" min="0" max="20" className="score-input" value={inputVal} onChange={e=>setInput(e.target.value)}/>
        :prediction&&isLocked?<span style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:20,color:"var(--muted)"}}>{side==="home"?prediction?.predictedHomeScore:prediction?.predictedAwayScore}</span>
        :null}
    </div>
  );

  return <div style={{background:"var(--dark2)",border:`1px solid ${isPending?"var(--orange)":finished?"rgba(26,107,60,.4)":"var(--dark3)"}`,borderRadius:12,overflow:"hidden",transition:"all .2s"}}>
    <div style={{background:"var(--dark3)",padding:"6px 14px",display:"flex",justifyContent:"space-between",alignItems:"center",gap:8}}>
      <span style={{fontSize:10,color:"var(--muted)",fontWeight:700,letterSpacing:.5}}>P{match.matchNumber}</span>
      <span className={`status-badge status-${match.status}`} style={{fontSize:9}}>
        {match.status==="SCHEDULED"?"Próximo":match.status==="LIVE"?"⚡ LIVE":match.status==="FINISHED"?"✓ FIN":"⚠️"}
      </span>
      <span style={{fontSize:10,color:"var(--muted)"}}>{fmt(match.scheduledAt)}</span>
      {isPts&&<span style={{fontSize:11,color:"var(--gold)",fontWeight:700}}>+{pts}pts</span>}
      {isPending&&<span style={{fontSize:10,color:"var(--orange)",fontWeight:700}}>●</span>}
      {onSimulate&&!finished&&!suspended&&<button className="btn btn-ghost btn-sm" style={{fontSize:10,color:"var(--orange)",padding:"2px 8px",marginLeft:"auto"}} onClick={()=>onSimulate(match.id)}>🎲</button>}
    </div>
    {teamRow(ht,match.homeScore,match.winner==="HOME",home,setHome,"home")}
    {teamRow(at,match.awayScore,match.winner==="AWAY",away,setAway,"away")}
    {canPred&&<div style={{padding:"6px 14px",borderTop:"1px solid var(--dark3)",display:"flex",gap:6,flexWrap:"wrap",alignItems:"center"}}>
      <button title="Pronóstico al azar" onClick={()=>{const h=Math.floor(Math.random()*5),a=Math.floor(Math.random()*5);setHome(String(h));setAway(String(a));if(h===a)setWinner(Math.random()>.5?"HOME":"AWAY");else setWinner("");}} className="btn btn-ghost btn-sm" style={{fontSize:11,color:"var(--orange)"}}>🎲 Al azar</button>
      {drawIn90&&<>
        <button className={`adv-btn ${winner==="HOME"?"selected":""}`} onClick={()=>setWinner("HOME")}>{ht?.code||"LOC"} ✓</button>
        <button className={`adv-btn ${winner==="AWAY"?"selected":""}`} onClick={()=>setWinner("AWAY")}>{at?.code||"VIS"} ✓</button>
      </>}
    </div>}
    {!finished&&isLocked&&<div style={{padding:"6px 14px",borderTop:"1px solid var(--dark3)",fontSize:11,color:"var(--red)"}}>🔒 Cerrado</div>}
  </div>;
}

// ─── MATCH CARD ───────────────────────────────────────────────────────────────
function MatchCard({match,prediction,pendingPred,onPendingChange,isKO,lockMinutes,onSimulate}){
  const initH = pendingPred?.home ?? prediction?.predictedHomeScore ?? "";
  const initA = pendingPred?.away ?? prediction?.predictedAwayScore ?? "";
  const initW = pendingPred?.winner ?? prediction?.predictedWinner ?? "";
  const [home,setHome]=useState(initH!==""?String(initH):"");
  const [away,setAway]=useState(initA!==""?String(initA):"");
  const [winner,setWinner]=useState(initW||"");
  const [locked,setLocked]=useState(false);const[timeLeft,setTimeLeft]=useState("");

  useEffect(()=>{
    if(!match.scheduledAt||match.status==="FINISHED")return;
    const lockTime=new Date(match.scheduledAt).getTime()-(lockMinutes??60)*60000;
    const upd=()=>{const diff=lockTime-Date.now();if(diff<=0){setLocked(true);setTimeLeft("");return;}const h=Math.floor(diff/3600000),m=Math.floor((diff%3600000)/60000);setTimeLeft(h>24?`Cierra en ${Math.floor(h/24)}d ${h%24}h`:h>0?`Cierra en ${h}h ${m}m`:`Cierra en ${m}m`);};
    upd();const iv=setInterval(upd,30000);return()=>clearInterval(iv);
  },[match.scheduledAt,match.status,lockMinutes]);

  const finished=match.status==="FINISHED",suspended=match.status==="SUSPENDED";
  const isLocked=locked||finished||suspended;
  const drawIn90=isKO&&parseInt(home)===parseInt(away)&&home!=="";
  const ht=match.homeTeam,at=match.awayTeam;

  // Auto-set winner from score
  useEffect(()=>{
    if(!isKO)return;
    if(parseInt(home)>parseInt(away))setWinner("HOME");
    else if(parseInt(away)>parseInt(home))setWinner("AWAY");
    else if(winner==="HOME"||winner==="AWAY")setWinner("");
  },[home,away,isKO]);

  // Report pending change to parent whenever inputs change
  useEffect(()=>{
    if(!onPendingChange||isLocked)return;
    const h=parseInt(home),a=parseInt(away);
    if(!isNaN(h)&&!isNaN(a)&&home!==""&&away!==""){
      const isDirty=h!==(prediction?.predictedHomeScore??-1)||a!==(prediction?.predictedAwayScore??-1)||(winner||null)!==(prediction?.predictedWinner??null);
      onPendingChange(match.id,isDirty?{home:h,away:a,winner:winner||null}:null);
    }else{
      onPendingChange(match.id,null);
    }
  },[home,away,winner]);

  const isPending=pendingPred!=null;
  const pts=prediction?.pointsEarned,isPts=prediction?.isCalculated;

  return <div className={`match-card ${prediction?"predicted":""} ${finished?"finished":""} ${isLocked&&!finished&&!suspended?"locked":""} ${suspended?"suspended":""} ${isPending&&!finished&&!suspended?"pending":""}`}>
    <div style={{display:"flex",justifyContent:"space-between",alignItems:"center",marginBottom:10,flexWrap:"wrap",gap:6}}>
      <span className={`status-badge status-${match.status}`}>
        {match.status==="SCHEDULED"?"Próximo":match.status==="LIVE"?"⚡ EN VIVO":match.status==="FINISHED"?"✓ Finalizado":match.status==="SUSPENDED"?"⚠️ Suspendido":"🔄 Postergado"}
      </span>
      <span style={{fontSize:11,color:"var(--muted)"}}>{fmt(match.scheduledAt)}</span>
      {match.originalScheduledAt&&<span style={{fontSize:10,color:"var(--orange)"}}>Orig: {fmt(match.originalScheduledAt)}</span>}
      {!finished&&!locked&&timeLeft&&<span className="lock-info">🔒 {timeLeft}</span>}
      {!finished&&isLocked&&!suspended&&<span className="lock-info">🔒 Cerrado</span>}
      {isPts&&<span style={{fontSize:13,color:"var(--gold)",fontWeight:700}}>+{pts} pts</span>}
      {isPending&&<span style={{fontSize:11,color:"var(--orange)",fontWeight:700}}>● Sin guardar</span>}
      {onSimulate&&!finished&&!suspended&&<button className="btn btn-ghost btn-sm" style={{fontSize:10,color:"var(--orange)",padding:"2px 8px"}} onClick={()=>onSimulate(match.id)}>🎲</button>}
    </div>
    {match.suspensionReason&&<div style={{fontSize:12,color:"var(--orange)",marginBottom:8}}>⚠️ {match.suspensionReason}</div>}
    <div className="match-teams">
      <div className="team-side home"><TeamLogo team={ht} size={36}/><span className="team-name">{ht?.name||"Por definir"}</span><span className="team-code">{ht?.code||"—"}</span></div>
      <div className="score-center">
        {finished?<div className="score-display">{match.homeScore}—{match.awayScore}</div>:<div className="score-vs">VS</div>}
      </div>
      <div className="team-side away" style={{alignItems:"flex-start",textAlign:"left"}}><TeamLogo team={at} size={36}/><span className="team-name">{at?.name||"Por definir"}</span><span className="team-code">{at?.code||"—"}</span></div>
    </div>
    {!finished&&!suspended&&onPendingChange&&!isLocked&&<>
      <div className="pred-row">
        <span style={{fontSize:12,color:"var(--muted)"}}>Tu pronóstico:</span>
        <input type="number" min="0" max="20" className="score-input" value={home} onChange={e=>setHome(e.target.value)}/>
        <span className="score-sep">—</span>
        <input type="number" min="0" max="20" className="score-input" value={away} onChange={e=>setAway(e.target.value)}/>
        <button title="Pronóstico al azar" onClick={()=>{const h=Math.floor(Math.random()*5),a=Math.floor(Math.random()*5);setHome(String(h));setAway(String(a));if(isKO&&h===a)setWinner(Math.random()>.5?"HOME":"AWAY");}} className="btn btn-ghost btn-sm" style={{fontSize:12,color:"var(--orange)",marginLeft:4}}>🎲</button>
        {isKO&&drawIn90&&<div style={{display:"flex",gap:6,flexWrap:"wrap"}}>
          <button className={`adv-btn ${winner==="HOME"?"selected":""}`} onClick={()=>setWinner("HOME")}>{ht?.code||"LOC"} clasifica</button>
          <button className={`adv-btn ${winner==="AWAY"?"selected":""}`} onClick={()=>setWinner("AWAY")}>{at?.code||"VIS"} clasifica</button>
        </div>}
      </div>
    </>}
    {!finished&&isLocked&&!suspended&&<div style={{marginTop:10,paddingTop:10,borderTop:"1px solid var(--dark3)",fontSize:12,color:"var(--red)"}}>🔒 Pronósticos cerrados{prediction&&<span style={{color:"var(--muted)",marginLeft:10}}>{prediction.predictedHomeScore}–{prediction.predictedAwayScore}</span>}</div>}
    {finished&&prediction&&<div className="pred-row">
      <span style={{fontSize:12,color:"var(--muted)"}}>Tu pronóstico:</span>
      <span style={{fontSize:16,fontFamily:"'Bebas Neue',sans-serif",color:"var(--muted)"}}>{prediction.predictedHomeScore}—{prediction.predictedAwayScore}</span>
      {prediction.predictedWinner&&<span style={{fontSize:11,color:"var(--muted)"}}>→ {prediction.predictedWinner==="HOME"?ht?.code:at?.code}</span>}
      <span style={{fontSize:13,color:"var(--gold)",fontWeight:700,marginLeft:"auto"}}>{isPts?`+${pts} pts`:"..."}</span>
    </div>}
  </div>;
}

// ─── AUTH PAGE ────────────────────────────────────────────────────────────────
function AuthPage({onAuth}){
  const [mode,setMode]=useState("login");
  const [form,setForm]=useState({username:"",email:"",password:""});
  const [loading,setLoading]=useState(false);const[error,setError]=useState("");
  const set=(k,v)=>setForm(f=>({...f,[k]:v}));
  async function submit(){
    setLoading(true);setError("");
    try{
      const d=mode==="login"
        ?await apiFetch("/auth/login",{method:"POST",body:JSON.stringify({email:form.email,password:form.password})})
        :await apiFetch("/auth/register",{method:"POST",body:JSON.stringify(form)});
      onAuth(d.token);
    }catch(e){setError(e.message);}
    setLoading(false);
  }
  return <div style={{minHeight:"100vh",display:"flex",alignItems:"center",justifyContent:"center",background:"var(--dark)",padding:24}}>
    <div className="modal" style={{maxWidth:420}}>
      <div style={{textAlign:"center",marginBottom:28}}>
        <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:44,color:"var(--gold)"}}>⚽ MUNDIAL</div>
        <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:28,color:"var(--white)",letterSpacing:4}}>PRODE 2026</div>
        <div style={{color:"var(--muted)",fontSize:13,marginTop:4}}>🇺🇸 USA · 🇨🇦 CANADÁ · 🇲🇽 MÉXICO</div>
      </div>
      <div className="tabs" style={{marginBottom:20}}>
        <button className={`tab ${mode==="login"?"active":""}`} onClick={()=>setMode("login")}>Ingresar</button>
        <button className={`tab ${mode==="register"?"active":""}`} onClick={()=>setMode("register")}>Registrarse</button>
      </div>
      {mode==="register"&&<div className="form-group"><label className="form-label">Usuario</label><input className="form-input" placeholder="Tu nombre de usuario" value={form.username} onChange={e=>set("username",e.target.value)}/></div>}
      <div className="form-group"><label className="form-label">Email</label><input className="form-input" type="email" placeholder="tu@email.com" value={form.email} onChange={e=>set("email",e.target.value)}/></div>
      <div className="form-group"><label className="form-label">Contraseña</label><input className="form-input" type="password" placeholder="••••••••" value={form.password} onChange={e=>set("password",e.target.value)} onKeyDown={e=>e.key==="Enter"&&submit()}/></div>
      {error&&<div className="form-error" style={{marginBottom:16}}>{error}</div>}
      <button className="btn btn-gold btn-lg" style={{width:"100%"}} onClick={submit} disabled={loading}>{loading?"Cargando...":mode==="login"?"Ingresar":"Crear cuenta"}</button>
    </div>
  </div>;
}

// ─── MATCHES PAGE ─────────────────────────────────────────────────────────────
function MatchesPage({token,tournamentId,tournament,user}){
  const [stage,setStage]=useState("GROUP");
  const [grp,setGrp]=useState("A");
  const [matches,setMatches]=useState([]);
  const [preds,setPreds]=useState({});
  const [pendingPreds,setPendingPreds]=useState({});
  const [loading,setLoading]=useState(true);
  const [saving,setSaving]=useState(false);
  const [saveMsg,setSaveMsg]=useState("");
  const [saveErr,setSaveErr]=useState("");
  const [viewMode,setViewMode]=useState("stage");
  const [allMatches,setAllMatches]=useState([]);
  const [datesLoaded,setDatesLoaded]=useState(false);
  const [selectedDate,setSelectedDate]=useState(null);

  const load=useCallback(async()=>{
    setLoading(true);
    try{
      const p=new URLSearchParams({stage});if(stage==="GROUP")p.set("group",grp);
      const d=await apiFetch(`/matches?${p}`);setMatches(d);
      if(token&&tournamentId){const ps=await apiFetch(`/predictions?tournamentId=${tournamentId}`,{},token);const m={};ps.forEach(p=>{m[p.matchId]=p;});setPreds(m);}
    }catch(e){}setLoading(false);
  },[stage,grp,token,tournamentId]);
  useEffect(()=>{load();},[load]);
  useEffect(()=>{
    if(viewMode!=="fecha"||datesLoaded)return;
    apiFetch("/matches").then(d=>{
      setAllMatches(d);setDatesLoaded(true);
      const dates=[...new Set(d.map(m=>m.scheduledAt.slice(0,10)))].sort();
      if(dates.length>0)setSelectedDate(dates[0]);
    }).catch(()=>{});
  },[viewMode,datesLoaded]);

  function handlePendingChange(matchId,data){
    setPendingPreds(prev=>{const next={...prev};if(data)next[matchId]=data;else delete next[matchId];return next;});
  }

  async function handleSaveAll(){
    if(!token||!tournamentId){setSaveErr("Seleccioná un torneo primero");return;}
    setSaving(true);setSaveMsg("");setSaveErr("");
    const entries=Object.entries(pendingPreds);
    let saved=0,errors=0;
    for(const [matchId,{home,away,winner}] of entries){
      try{
        const p=await apiFetch("/predictions",{method:"POST",body:JSON.stringify({matchId:parseInt(matchId),tournamentId,homeScore:home,awayScore:away,predictedWinner:winner})},token);
        setPreds(prev=>({...prev,[matchId]:p}));
        saved++;
      }catch(e){errors++;}
    }
    setPendingPreds({});
    setSaving(false);
    if(errors===0){setSaveMsg(`${saved} pronóstico${saved!==1?"s":""} guardado${saved!==1?"s":""} ✓`);}
    else{setSaveErr(`${errors} no se pudieron guardar`);}
    setTimeout(()=>{setSaveMsg("");setSaveErr("");},4000);
  }

  async function handleSimulate(matchId){
    try{
      await apiFetch(`/admin/matches/${matchId}/simulate`,{method:"POST"},token);
      load();
      if(viewMode==="fecha"){apiFetch("/matches").then(d=>setAllMatches(d)).catch(()=>{});}
    }catch(e){alert("Error al simular: "+e.message);}
  }
  const simProp=user?.isSuperUser?handleSimulate:null;

  const pendingCount=Object.keys(pendingPreds).length;
  const isKO=stage!=="GROUP";
  const groups=["A","B","C","D","E","F","G","H","I","J","K","L"];
  const matchDates=[...new Set(allMatches.map(m=>m.scheduledAt.slice(0,10)))].sort();
  const dateMatches=selectedDate?allMatches.filter(m=>m.scheduledAt.slice(0,10)===selectedDate):[];

  return <div>
    <div className="page-header">
      <div className="page-title">PARTIDOS</div>
      <div className="page-sub">{tournament?<>Torneo: <strong style={{color:"var(--gold)"}}>{tournament.name}</strong> · Cierre {tournament.predictionLockMinutes>=1440?`${Math.round(tournament.predictionLockMinutes/1440)}d`:tournament.predictionLockMinutes+"min"} antes</>:"Seleccioná un torneo para pronosticar"}</div>
    </div>

    {/* Sticky save bar */}
    {pendingCount>0&&<div className="save-bar">
      <span style={{fontSize:13,color:"var(--muted)"}}>
        <strong style={{color:"var(--orange)"}}>{pendingCount}</strong> pronóstico{pendingCount!==1?"s":""} sin guardar
      </span>
      <button className="btn btn-gold btn-sm" onClick={handleSaveAll} disabled={saving}>
        {saving?"Guardando...":"💾 Guardar todos"}
      </button>
      {saveErr&&<span style={{fontSize:12,color:"var(--red)"}}>{saveErr}</span>}
    </div>}
    {saveMsg&&<div style={{color:"var(--green)",fontSize:13,marginBottom:12,background:"rgba(26,107,60,.1)",border:"1px solid var(--green)",borderRadius:8,padding:"8px 14px"}}>{saveMsg}</div>}

    <div style={{display:"flex",gap:6,marginBottom:12}}>
      <button className={`adv-btn ${viewMode==="stage"?"selected":""}`} onClick={()=>setViewMode("stage")}>⚡ Por Fase</button>
      <button className={`adv-btn ${viewMode==="fecha"?"selected":""}`} onClick={()=>setViewMode("fecha")}>📅 Por Fecha</button>
    </div>
    {viewMode==="stage"&&<>
      <div className="tabs">{STAGE_ORDER.map(s=><button key={s} className={`tab ${stage===s?"active":""}`} onClick={()=>setStage(s)}>{STAGE_LABEL[s]}</button>)}</div>
      {stage==="GROUP"&&<div className="tabs" style={{marginBottom:16}}>{groups.map(g=><button key={g} className={`tab ${grp===g?"active":""}`} onClick={()=>setGrp(g)}>{g}</button>)}</div>}
      {loading?<div style={{color:"var(--muted)",textAlign:"center",padding:40}}>Cargando partidos...</div>:<div>
        {stage!=="GROUP"&&<div style={{color:"var(--gold)",fontFamily:"'Bebas Neue',sans-serif",fontSize:22,marginBottom:16}}>{STAGE_FULL[stage]}</div>}
        {matches.length===0&&<div style={{color:"var(--muted)",textAlign:"center",padding:40}}>No hay partidos para esta fase todavía</div>}
        {isKO
          ?<div style={{display:"grid",gridTemplateColumns:"repeat(auto-fill,minmax(300px,1fr))",gap:12}}>
            {matches.map(m=><KOBracketCard key={m.id} match={m} prediction={preds[m.id]} pendingPred={pendingPreds[m.id]} onPendingChange={token&&tournamentId?handlePendingChange:null} lockMinutes={tournament?.predictionLockMinutes} onSimulate={simProp}/>)}
          </div>
          :matches.map(m=><MatchCard key={m.id} match={m} prediction={preds[m.id]} pendingPred={pendingPreds[m.id]} onPendingChange={token&&tournamentId?handlePendingChange:null} isKO={false} lockMinutes={tournament?.predictionLockMinutes} onSimulate={simProp}/>)
        }
      </div>}
    </>}
    {viewMode==="fecha"&&<>
      {!datesLoaded
        ?<div style={{color:"var(--muted)",textAlign:"center",padding:40}}>Cargando fechas...</div>
        :<>
          <div className="tabs" style={{flexWrap:"wrap"}}>
            {matchDates.map(d=><button key={d} className={`tab ${selectedDate===d?"active":""}`} onClick={()=>setSelectedDate(d)}>{fmtFechaLabel(d)}</button>)}
          </div>
          {selectedDate&&<div style={{color:"var(--gold)",fontFamily:"'Bebas Neue',sans-serif",fontSize:18,marginBottom:12,textTransform:"capitalize"}}>{fmtFechaFull(selectedDate)} — {dateMatches.length} {dateMatches.length===1?"partido":"partidos"}</div>}
          {dateMatches.length===0&&<div style={{color:"var(--muted)",textAlign:"center",padding:40}}>No hay partidos en esta fecha</div>}
          {dateMatches.map(m=>m.stage!=="GROUP"
            ?<KOBracketCard key={m.id} match={m} prediction={preds[m.id]} pendingPred={pendingPreds[m.id]} onPendingChange={token&&tournamentId?handlePendingChange:null} lockMinutes={tournament?.predictionLockMinutes} onSimulate={simProp}/>
            :<MatchCard key={m.id} match={m} prediction={preds[m.id]} pendingPred={pendingPreds[m.id]} onPendingChange={token&&tournamentId?handlePendingChange:null} isKO={false} lockMinutes={tournament?.predictionLockMinutes} onSimulate={simProp}/>
          )}
        </>}
    </>}
  </div>;
}

// ─── TOURNAMENTS PAGE ─────────────────────────────────────────────────────────
function TournamentsPage({token,user,activeTournament,onSelectTournament}){
  const [tournaments,setTournaments]=useState([]);
  const [mode,setMode]=useState("list");
  const [joinCode,setJoinCode]=useState("");
  const [form,setForm]=useState({name:"",description:"",isPublic:false,requiresApproval:false,pointsExactScore:3,pointsCorrectResult:1,pointsCorrectWinnerKO:2,predictionLockMinutes:60,enableExactScore:true,enableCorrectResult:true,enableKOWinner:true});
  const [loading,setLoading]=useState(false);
  const [msg,setMsg]=useState("");const[err,setErr]=useState("");
  const [editModal,setEditModal]=useState(null);
  const [requests,setRequests]=useState({});
  const [joinRequests,setJoinRequests]=useState([]);
  const [tableModal,setTableModal]=useState(null); // {tournament, leaderboard, loading}
  const [publicTourneys,setPublicTourneys]=useState([]);
  const [joiningPublic,setJoiningPublic]=useState(null);

  useEffect(()=>{loadAll();loadPublic();},[]);
  async function loadAll(){try{const d=await apiFetch("/tournaments",{},token);setTournaments(d);const jr=await apiFetch("/tournaments/my-join-requests",{},token);setJoinRequests(jr);}catch(e){}}
  async function loadPublic(){try{const d=await apiFetch("/tournaments/public",{},token);setPublicTourneys(d);}catch(e){}}
  const setF=(k,v)=>setForm(f=>({...f,[k]:v}));

  async function handleJoin(){
    setLoading(true);setErr("");setMsg("");
    try{const d=await apiFetch("/tournaments/join",{method:"POST",body:JSON.stringify({code:joinCode})},token);setMsg(d.message);setJoinCode("");await loadAll();}catch(e){setErr(e.message);}
    setLoading(false);
  }
  async function handleCreate(){
    setLoading(true);setErr("");
    try{await apiFetch("/tournaments",{method:"POST",body:JSON.stringify({name:form.name,description:form.description,isPublic:form.isPublic,requiresApproval:form.requiresApproval,pointsExactScore:form.pointsExactScore,pointsCorrectResult:form.pointsCorrectResult,pointsCorrectWinnerKO:form.pointsCorrectWinnerKO,predictionLockMinutes:form.predictionLockMinutes,enableExactScore:form.enableExactScore,enableCorrectResult:form.enableCorrectResult,enableKOWinner:form.enableKOWinner})},token);setMsg("Torneo creado ✓");setMode("list");await loadAll();}catch(e){setErr(e.message);}
    setLoading(false);
  }
  async function handleSaveSettings(){
    setLoading(true);setErr("");
    try{await apiFetch(`/tournaments/${editModal.id}/settings`,{method:"PUT",body:JSON.stringify({lockMinutes:editModal.lockMinutes,requiresApproval:editModal.requiresApproval,pointsExactScore:editModal.pExact,pointsCorrectResult:editModal.pResult,pointsCorrectWinnerKO:editModal.pKO,enableExactScore:editModal.enExact,enableCorrectResult:editModal.enResult,enableKOWinner:editModal.enKO})},token);setMsg("Configuración guardada ✓");setEditModal(null);await loadAll();}catch(e){setErr(e.message);}
    setLoading(false);
  }
  async function loadRequests(tid){try{const d=await apiFetch(`/tournaments/${tid}/requests`,{},token);setRequests(r=>({...r,[tid]:d}));}catch(e){}}
  async function reviewReq(reqId,approve,tid){try{await apiFetch(`/tournaments/requests/${reqId}`,{method:"PUT",body:JSON.stringify({approve,note:null})},token);await loadRequests(tid);await loadAll();}catch(e){alert(e.message);}}

  const pendingJoinReqs=joinRequests.filter(r=>r.status==="PENDING");
  const setEM=(k,v)=>setEditModal(m=>({...m,[k]:v}));

  return <div>
    <div className="page-header"><div className="page-title">MIS TORNEOS</div><div className="page-sub">Creá o unite a torneos con amigos</div></div>

    {pendingJoinReqs.length>0&&<div className="card" style={{marginBottom:24,borderColor:"rgba(45,107,228,.4)"}}>
      <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:18,color:"#7EB8F7",marginBottom:12}}>⏳ SOLICITUDES PENDIENTES</div>
      {pendingJoinReqs.map(r=><div key={r.id} className="stat-row">
        <div style={{flex:1}}><span style={{fontWeight:600}}>{r.tournament.name}</span><span className="badge badge-blue" style={{marginLeft:8}}>Esperando aprobación</span></div>
        <span style={{fontSize:12,color:"var(--muted)"}}>{fmtDate(r.requestedAt)}</span>
      </div>)}
    </div>}

    <div style={{display:"flex",gap:12,marginBottom:24,flexWrap:"wrap"}}>
      <button className="btn btn-gold" onClick={()=>setMode("create")}>+ Crear torneo</button>
      <button className="btn btn-ghost" onClick={()=>setMode("join")}>🔑 Unirme con código</button>
    </div>

    {mode==="join"&&<div className="card" style={{marginBottom:24}}>
      <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:20,marginBottom:12,color:"var(--gold)"}}>UNIRME A UN TORNEO</div>
      <div style={{display:"flex",gap:12,flexWrap:"wrap"}}>
        <input className="form-input" placeholder="Código (ej: AB3X7Y)" value={joinCode} onChange={e=>setJoinCode(e.target.value.toUpperCase())} style={{letterSpacing:4,fontSize:18,fontFamily:"'Bebas Neue',sans-serif",flex:1}}/>
        <button className="btn btn-green" onClick={handleJoin} disabled={loading||!joinCode}>{loading?"...":"Unirme"}</button>
      </div>
      {err&&<div className="form-error" style={{marginTop:8}}>{err}</div>}
      {msg&&<div style={{color:"var(--green)",fontSize:13,marginTop:8}}>{msg}</div>}
    </div>}

    {mode==="create"&&<div className="card" style={{marginBottom:24}}>
      <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:20,marginBottom:16,color:"var(--gold)"}}>CREAR TORNEO</div>
      <div className="form-group"><label className="form-label">Nombre</label><input className="form-input" placeholder="Prode de la Oficina" value={form.name} onChange={e=>setF("name",e.target.value)}/></div>
      <div className="form-group"><label className="form-label">Descripción (opcional)</label><input className="form-input" value={form.description} onChange={e=>setF("description",e.target.value)}/></div>

      {/* Feature toggles with explanations */}
      <div className="form-group">
        <div style={{fontWeight:700,fontSize:14,marginBottom:10}}>⚙️ Opciones de puntuación</div>
        {[
          ["enableExactScore","🎯 Resultado exacto",PTS_HELP.exact,"pointsExactScore"],
          ["enableCorrectResult","✓ Ganador / empate (grupos)",PTS_HELP.result,"pointsCorrectResult"],
          ["enableKOWinner","🏆 Ganador en eliminatorias",PTS_HELP.ko,"pointsCorrectWinnerKO"],
        ].map(([key,label,help,ptsKey])=><div key={key} style={{background:"var(--dark3)",borderRadius:10,padding:"12px 14px",marginBottom:8}}>
          <div style={{display:"flex",alignItems:"center",gap:10,marginBottom:6}}>
            <Toggle on={form[key]} onChange={v=>setF(key,v)}/>
            <span style={{fontWeight:600,fontSize:14}}>{label}</span>
            <HelpTooltip text={help}/>
            {form[key]&&<div style={{marginLeft:"auto",display:"flex",alignItems:"center",gap:6}}>
              <span style={{fontSize:12,color:"var(--muted)"}}>Pts:</span>
              <input type="number" min="0" max="20" className="pts-input" value={form[ptsKey]} onChange={e=>setF(ptsKey,parseInt(e.target.value)||0)}/>
            </div>}
          </div>
          {!form[key]&&<div style={{fontSize:12,color:"var(--muted)"}}>Desactivado — no suma puntos por este criterio</div>}
        </div>)}
      </div>

      <div className="form-group">
        <label className="form-label">🔒 Cierre de pronósticos</label>
        <div style={{display:"flex",gap:6,flexWrap:"wrap",marginTop:4}}>
          {LOCK_PRESETS.map(p=><button key={p.v} className={`adv-btn ${form.predictionLockMinutes===p.v?"selected":""}`} onClick={()=>setF("predictionLockMinutes",p.v)}>{p.l} antes</button>)}
        </div>
      </div>
      <div style={{display:"flex",gap:20,marginBottom:16,flexWrap:"wrap"}}>
        <label style={{display:"flex",alignItems:"center",gap:8,cursor:"pointer",fontSize:14}}><input type="checkbox" checked={form.isPublic} onChange={e=>setF("isPublic",e.target.checked)} style={{accentColor:"var(--gold)"}}/>🌐 Público</label>
        <label style={{display:"flex",alignItems:"center",gap:8,cursor:"pointer",fontSize:14}}><input type="checkbox" checked={form.requiresApproval} onChange={e=>setF("requiresApproval",e.target.checked)} style={{accentColor:"var(--gold)"}}/>🛡️ Requiere aprobación</label>
      </div>
      <div style={{display:"flex",gap:12}}>
        <button className="btn btn-gold" onClick={handleCreate} disabled={loading||!form.name}>{loading?"...":"Crear torneo"}</button>
        <button className="btn btn-ghost" onClick={()=>setMode("list")}>Cancelar</button>
      </div>
      {err&&<div className="form-error" style={{marginTop:8}}>{err}</div>}
    </div>}

    {msg&&mode==="list"&&<div style={{color:"var(--green)",fontSize:13,marginBottom:16}}>{msg}</div>}

    {/* Edit modal */}
    {editModal&&<div className="overlay" onClick={()=>setEditModal(null)}>
      <div className="modal" onClick={e=>e.stopPropagation()}>
        <div className="modal-title">⚙️ CONFIGURAR TORNEO</div>
        <div className="form-group">
          <label className="form-label">🔒 Cierre de pronósticos</label>
          <div style={{display:"flex",gap:6,flexWrap:"wrap"}}>
            {LOCK_PRESETS.map(p=><button key={p.v} className={`adv-btn ${editModal.lockMinutes===p.v?"selected":""}`} onClick={()=>setEM("lockMinutes",p.v)}>{p.l} antes</button>)}
          </div>
        </div>
        <div style={{fontWeight:700,fontSize:14,marginBottom:10}}>⚙️ Opciones de puntuación</div>
        {[
          ["enExact","🎯 Resultado exacto",PTS_HELP.exact,"pExact"],
          ["enResult","✓ Ganador / empate (grupos)",PTS_HELP.result,"pResult"],
          ["enKO","🏆 Ganador en eliminatorias",PTS_HELP.ko,"pKO"],
        ].map(([key,label,help,ptsKey])=><div key={key} style={{background:"var(--dark3)",borderRadius:10,padding:"12px 14px",marginBottom:8}}>
          <div style={{display:"flex",alignItems:"center",gap:10,marginBottom:4}}>
            <Toggle on={editModal[key]} onChange={v=>setEM(key,v)}/>
            <span style={{fontWeight:600,fontSize:14}}>{label}</span>
            <HelpTooltip text={help}/>
            {editModal[key]&&<div style={{marginLeft:"auto",display:"flex",alignItems:"center",gap:6}}>
              <span style={{fontSize:12,color:"var(--muted)"}}>Pts:</span>
              <input type="number" min="0" max="20" className="pts-input" value={editModal[ptsKey]} onChange={e=>setEM(ptsKey,parseInt(e.target.value)||0)}/>
            </div>}
          </div>
        </div>)}
        <div style={{marginBottom:16}}>
          <label className="form-label">🛡️ Control de acceso</label>
          <div className="toggle-wrap" style={{marginTop:8}}>
            <Toggle on={editModal.requiresApproval} onChange={v=>setEM("requiresApproval",v)}/>
            <span style={{fontSize:14}}>{editModal.requiresApproval?"Requiere aprobación":"Acceso libre con código"}</span>
          </div>
        </div>
        <div style={{display:"flex",gap:12}}>
          <button className="btn btn-gold" onClick={handleSaveSettings} disabled={loading}>{loading?"...":"Guardar cambios"}</button>
          <button className="btn btn-ghost" onClick={()=>setEditModal(null)}>Cancelar</button>
        </div>
        {err&&<div className="form-error" style={{marginTop:8}}>{err}</div>}
      </div>
    </div>}

    <div className="groups-grid">
      {tournaments.map(t=>{
        const isOwner=t.ownerId===user?.id;
        const pendingReqs=requests[t.id]||[];
        return <div key={t.id} className="tourn-card" onClick={()=>onSelectTournament(t)} style={{borderColor:activeTournament?.id===t.id?"var(--gold)":undefined}}>
          {activeTournament?.id===t.id&&<div style={{fontSize:11,color:"var(--gold)",marginBottom:8}}>● ACTIVO</div>}
          <div className="tourn-name">{t.name}</div>
          <div className="tourn-code">{t.code}</div>
          <div style={{display:"flex",gap:6,marginTop:10,flexWrap:"wrap"}}>
            <span className="chip">👥 {t.memberCount}</span>
            {t.isPublic&&<span className="chip chip-green">🌐 Público</span>}
            {t.requiresApproval&&<span className="chip chip-blue">🛡️</span>}
            <span className="chip">🔒 {t.predictionLockMinutes>=1440?`${Math.round(t.predictionLockMinutes/1440)}d`:t.predictionLockMinutes+"min"}</span>
          </div>
          <div style={{display:"flex",gap:8,marginTop:8,fontSize:11,color:"var(--muted)",flexWrap:"wrap"}}>
            {t.enableExactScore&&<span>🎯{t.pointsExactScore}pts</span>}
            {t.enableCorrectResult&&<span>✓{t.pointsCorrectResult}pt</span>}
            {t.enableKOWinner&&<span>🏆{t.pointsCorrectWinnerKO}pts</span>}
          </div>
          <div style={{marginTop:12,paddingTop:12,borderTop:"1px solid var(--dark3)"}} onClick={e=>e.stopPropagation()}>
            <div style={{display:"flex",gap:8,flexWrap:"wrap"}}>
              <button className="btn btn-gold btn-sm" onClick={async()=>{
                setTableModal({tournament:t,leaderboard:null,loading:true});
                try{const lb=await apiFetch(`/tournaments/${t.id}/leaderboard`,{},token);setTableModal({tournament:t,leaderboard:lb,loading:false});}
                catch(e){setTableModal(null);}
              }}>📊 Ver tabla</button>
              {isOwner&&<button className="btn btn-ghost btn-sm" onClick={()=>setEditModal({id:t.id,lockMinutes:t.predictionLockMinutes,requiresApproval:t.requiresApproval,pExact:t.pointsExactScore,pResult:t.pointsCorrectResult,pKO:t.pointsCorrectWinnerKO,enExact:t.enableExactScore,enResult:t.enableCorrectResult,enKO:t.enableKOWinner})}>⚙️ Configurar</button>}
              {isOwner&&t.requiresApproval&&<button className="btn btn-ghost btn-sm" onClick={async()=>{await loadRequests(t.id);}}>🙋 Solicitudes {pendingReqs.length>0&&<span className="badge badge-gold">{pendingReqs.length}</span>}</button>}
            </div>
            {pendingReqs.length>0&&<div style={{marginTop:10}}>
              {pendingReqs.map(r=><div key={r.id} className="req-card">
                <div style={{width:36,height:36,borderRadius:"50%",overflow:"hidden",flexShrink:0}}><img src={r.user.avatarUrl||`https://api.dicebear.com/7.x/avataaars/svg?seed=${r.user.username}`} style={{width:"100%"}} alt=""/></div>
                <div style={{flex:1}}><div style={{fontWeight:600,fontSize:13}}>{r.user.username}</div><div style={{fontSize:11,color:"var(--muted)"}}>{r.user.email}</div></div>
                <div style={{display:"flex",gap:6}}>
                  <button className="btn btn-green btn-sm" onClick={()=>reviewReq(r.id,true,t.id)}>✓ Aceptar</button>
                  <button className="btn btn-red btn-sm" onClick={()=>reviewReq(r.id,false,t.id)}>✕</button>
                </div>
              </div>)}
            </div>}
          </div>
        </div>;
      })}
      {tournaments.length===0&&<div style={{color:"var(--muted)",gridColumn:"1/-1",textAlign:"center",padding:40}}>¡Creá un torneo o unite a uno con un código!</div>}
    </div>

    {/* Torneos Públicos */}
    {publicTourneys.length>0&&<div style={{marginTop:32}}>
      <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:24,color:"var(--gold)",marginBottom:6}}>🌐 TORNEOS PÚBLICOS DISPONIBLES</div>
      <div style={{fontSize:13,color:"var(--muted)",marginBottom:16}}>Torneos abiertos que podés unirte sin necesitar un código</div>
      <div className="groups-grid">
        {publicTourneys.map(t=><div key={t.id} className="tourn-card">
          <div className="tourn-name">{t.name}</div>
          <div className="tourn-code">{t.code}</div>
          {t.description&&<div style={{fontSize:13,color:"var(--muted)",marginTop:6,marginBottom:4}}>{t.description}</div>}
          <div style={{display:"flex",gap:6,marginTop:8,flexWrap:"wrap"}}>
            <span className="chip">👥 {t.memberCount}</span>
            {t.requiresApproval&&<span className="chip chip-blue">🛡️ Requiere aprobación</span>}
            <span className="chip">🔒 {t.predictionLockMinutes>=1440?`${Math.round(t.predictionLockMinutes/1440)}d`:t.predictionLockMinutes+"min"}</span>
          </div>
          <div style={{display:"flex",gap:8,marginTop:8,fontSize:11,color:"var(--muted)",flexWrap:"wrap"}}>
            {t.enableExactScore&&<span>🎯{t.pointsExactScore}pts</span>}
            {t.enableCorrectResult&&<span>✓{t.pointsCorrectResult}pt</span>}
            {t.enableKOWinner&&<span>🏆{t.pointsCorrectWinnerKO}pts</span>}
          </div>
          <div style={{marginTop:12,paddingTop:12,borderTop:"1px solid var(--dark3)"}}>
            <button className="btn btn-green btn-sm" disabled={joiningPublic===t.id}
              onClick={async()=>{
                setJoiningPublic(t.id);setErr("");setMsg("");
                try{
                  const d=await apiFetch("/tournaments/join",{method:"POST",body:JSON.stringify({code:t.code})},token);
                  setMsg(d.message);await loadAll();await loadPublic();
                }catch(e){setErr(e.message);}
                setJoiningPublic(null);
              }}>
              {joiningPublic===t.id?"...":t.requiresApproval?"🙋 Pedir unirme":"🚀 Unirme"}
            </button>
          </div>
        </div>)}
      </div>
      {(msg||err)&&<div style={{marginTop:12,fontSize:13,color:err?"var(--red)":"var(--green)"}}>{err||msg}</div>}
    </div>}

    {/* Tournament table modal */}
    {tableModal&&<div className="overlay" onClick={()=>setTableModal(null)}>
      <div className="modal" style={{maxWidth:520}} onClick={e=>e.stopPropagation()}>
        <div style={{display:"flex",justifyContent:"space-between",alignItems:"flex-start",marginBottom:20}}>
          <div>
            <div className="modal-title" style={{marginBottom:4}}>📊 {tableModal.tournament.name}</div>
            <div style={{fontSize:12,color:"var(--muted)"}}>Código: <strong style={{fontFamily:"'Bebas Neue',sans-serif",letterSpacing:2,color:"var(--gold)"}}>{tableModal.tournament.code}</strong></div>
          </div>
          <button className="btn btn-ghost btn-sm" onClick={()=>setTableModal(null)}>✕</button>
        </div>

        {tableModal.loading
          ?<div style={{textAlign:"center",padding:40,color:"var(--muted)"}}>Cargando...</div>
          :tableModal.leaderboard?.length===0
            ?<div style={{textAlign:"center",padding:40,color:"var(--muted)"}}>Todavía no hay puntos en este torneo</div>
            :<div style={{overflowX:"auto"}}>
              {/* Header bar */}
              <div style={{background:"linear-gradient(135deg,var(--green2),var(--dark3))",borderRadius:"8px 8px 0 0",padding:"10px 14px",display:"flex",justifyContent:"space-between",alignItems:"center",marginBottom:2}}>
                <span style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:13,color:"var(--gold)",letterSpacing:1.5}}>POSICIÓN — PARTICIPANTE</span>
                <span style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:13,color:"var(--gold)",letterSpacing:1.5}}>PUNTOS</span>
              </div>
              <table className="tourn-table" style={{borderRadius:"0 0 8px 8px",overflow:"hidden"}}>
                <tbody>
                  {tableModal.leaderboard.map((m,i)=>{
                    const pos=m.position||i+1;
                    const medal=pos===1?"🥇":pos===2?"🥈":pos===3?"🥉":null;
                    const isMe=m.user?.id===user?.id;
                    return <tr key={m.user.id} className={isMe?"me":""}>
                      <td style={{width:44}}>
                        {medal
                          ?<span style={{fontSize:22}}>{medal}</span>
                          :<span className="pos" style={{color:"var(--muted)"}}>{pos}</span>}
                      </td>
                      <td>
                        <div style={{display:"flex",alignItems:"center",gap:10}}>
                          <div style={{width:32,height:32,borderRadius:"50%",overflow:"hidden",border:isMe?"2px solid var(--gold)":"2px solid var(--dark3)",flexShrink:0}}>
                            <img src={m.user.avatarUrl||`https://api.dicebear.com/7.x/avataaars/svg?seed=${m.user.username}`} style={{width:"100%"}} alt=""/>
                          </div>
                          <div>
                            <div style={{fontWeight:700,fontSize:14,color:isMe?"var(--gold)":"var(--white)"}}>{m.user.username}{isMe&&" (vos)"}</div>
                            <div style={{fontSize:11,color:"var(--muted)"}}>🎯 {m.exactPredictions} exactos · ✓ {m.correctResultPredictions} resultados</div>
                          </div>
                        </div>
                      </td>
                      <td style={{color:m.totalPoints>0?"var(--gold)":"var(--muted)"}}>{m.totalPoints}</td>
                    </tr>;
                  })}
                </tbody>
              </table>
            </div>
        }
      </div>
    </div>}
  </div>;
}

// ─── RANKING ROW component ────────────────────────────────────────────────────
function RankingRow({entry, currentUserId, showTournaments=false}){
  const isMe = entry.userId===currentUserId || entry.user?.id===currentUserId;
  const pos = entry.position;
  const medal = pos===1?"🥇":pos===2?"🥈":pos===3?"🥉":`#${pos}`;
  const username = entry.username || entry.user?.username || "?";
  const avatar = entry.avatarUrl || entry.user?.avatarUrl ||
    `https://api.dicebear.com/7.x/avataaars/svg?seed=${username}`;
  const pts = entry.totalPoints;
  const exact = entry.exactPredictions ?? entry.exactPredictions ?? 0;
  const correct = entry.correctResults ?? entry.correctResultPredictions ?? 0;
  return <div className={`lb-row ${isMe?"me":""}`} style={{
    borderLeft: isMe?"3px solid var(--gold)":undefined,
    background: isMe?"rgba(245,200,66,.05)":undefined
  }}>
    <div className={`lb-pos ${pos===1?"top1":pos===2?"top2":pos===3?"top3":""}`}
      style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:pos<=3?28:20,minWidth:36}}>
      {medal}
    </div>
    <div className="lb-avatar"><img src={avatar} alt="" onError={e=>e.target.src=`https://api.dicebear.com/7.x/avataaars/svg?seed=${username}`}/></div>
    <div style={{flex:1,minWidth:0}}>
      <div style={{fontWeight:700,fontSize:15,display:"flex",alignItems:"center",gap:8,flexWrap:"wrap"}}>
        {username}
        {isMe&&<span style={{background:"rgba(245,200,66,.2)",color:"var(--gold)",fontSize:10,fontWeight:700,padding:"2px 8px",borderRadius:20}}>VOS</span>}
      </div>
      <div style={{fontSize:11,color:"var(--muted)",marginTop:3}}>
        🎯 {exact} exactos &nbsp;·&nbsp; ✓ {correct} resultados
        {showTournaments&&entry.tournamentsCount>1&&<span>&nbsp;·&nbsp; 🏆 {entry.tournamentsCount} torneos</span>}
      </div>
    </div>
    <div style={{textAlign:"right",flexShrink:0}}>
      <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:28,color:pts>0?"var(--gold)":"var(--muted)",lineHeight:1}}>
        {pts}
      </div>
      <div style={{fontSize:10,color:"var(--muted)"}}>PUNTOS</div>
    </div>
  </div>;
}

// ─── LEADERBOARD PAGE ─────────────────────────────────────────────────────────
function LeaderboardPage({token,user}){
  const [globalLb,setGlobalLb]=useState([]);
  const [loading,setLoading]=useState(true);

  useEffect(()=>{
    apiFetch("/leaderboard/global",{},token)
      .then(setGlobalLb)
      .catch(console.error)
      .finally(()=>setLoading(false));
  },[token]);

  const myGlobalPos = globalLb.find(e=>e.userId===user?.id);

  return <div>
    <div className="page-header">
      <div className="page-title">📊 RANKING</div>
      <div className="page-sub">Posiciones actualizadas automáticamente con cada resultado</div>
    </div>

    {/* My quick stats banner */}
    {myGlobalPos&&<div style={{background:"linear-gradient(135deg,rgba(26,107,60,.3),rgba(15,74,40,.2))",border:"1px solid rgba(26,107,60,.5)",borderRadius:12,padding:"16px 20px",marginBottom:24,display:"flex",gap:20,alignItems:"center",flexWrap:"wrap"}}>
      <div style={{width:48,height:48,borderRadius:"50%",overflow:"hidden",border:"2px solid var(--gold)",flexShrink:0}}>
        <img src={user?.avatarUrl||`https://api.dicebear.com/7.x/avataaars/svg?seed=${user?.username}`} style={{width:"100%"}} alt=""/>
      </div>
      <div style={{flex:1}}>
        <div style={{fontWeight:700,fontSize:16}}>{user?.username} <span style={{color:"var(--muted)",fontSize:13,fontWeight:400}}>— tu posición global</span></div>
        <div style={{fontSize:13,color:"var(--muted)",marginTop:2}}>🎯 {myGlobalPos.exactPredictions} exactos · ✓ {myGlobalPos.correctResults} resultados</div>
      </div>
      <div style={{textAlign:"center"}}>
        <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:36,color:"var(--gold)",lineHeight:1}}>{myGlobalPos.totalPoints}</div>
        <div style={{fontSize:11,color:"var(--muted)"}}>PUNTOS TOTALES</div>
      </div>
      <div style={{textAlign:"center"}}>
        <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:36,color:"var(--white)",lineHeight:1}}>
          {myGlobalPos.position===1?"🥇":myGlobalPos.position===2?"🥈":myGlobalPos.position===3?"🥉":`#${myGlobalPos.position}`}
        </div>
        <div style={{fontSize:11,color:"var(--muted)"}}>de {globalLb.length} jugadores</div>
      </div>
    </div>}

    {loading&&<div style={{color:"var(--muted)",textAlign:"center",padding:60}}>Cargando rankings...</div>}

    {/* GLOBAL RANKING */}
    {!loading&&<div>
      <div style={{display:"flex",justifyContent:"space-between",alignItems:"center",marginBottom:16}}>
        <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:20,color:"var(--gold)"}}>🌍 RANKING GENERAL — TODOS LOS JUGADORES</div>
        <span style={{fontSize:12,color:"var(--muted)"}}>{globalLb.length} jugadores registrados</span>
      </div>
      {globalLb.length===0
        ?<div style={{color:"var(--muted)",textAlign:"center",padding:60,background:"var(--dark2)",borderRadius:12}}>
          <div style={{fontSize:40,marginBottom:12}}>🏆</div>
          <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:22}}>EL TORNEO TODAVÍA NO EMPEZÓ</div>
          <div style={{fontSize:14,marginTop:8}}>Los puntos aparecen automáticamente cuando termina cada partido</div>
        </div>
        :<div>
          {/* Podium top 3 */}
          {globalLb.length>=3&&<div style={{display:"grid",gridTemplateColumns:"1fr 1fr 1fr",gap:10,marginBottom:20}}>
            {[globalLb[1],globalLb[0],globalLb[2]].map((e,i)=>{
              const heights=["160px","200px","130px"];
              const colors=["#C0C0C0","#FFD700","#CD7F32"];
              const medals=["🥈","🥇","🥉"];
              const realIdx=[1,0,2][i];
              return e?<div key={e.userId} style={{background:"var(--dark2)",border:`2px solid ${colors[i]}`,borderRadius:12,padding:"16px 12px",textAlign:"center",display:"flex",flexDirection:"column",alignItems:"center",justifyContent:"flex-end",minHeight:heights[i],position:"relative",transition:"transform .2s"}}>
                <div style={{fontSize:32,marginBottom:6}}>{medals[i]}</div>
                <div style={{width:44,height:44,borderRadius:"50%",overflow:"hidden",border:`2px solid ${colors[i]}`,marginBottom:8}}>
                  <img src={e.avatarUrl||`https://api.dicebear.com/7.x/avataaars/svg?seed=${e.username}`} style={{width:"100%"}} alt=""/>
                </div>
                <div style={{fontWeight:700,fontSize:13,marginBottom:4,color:e.userId===user?.id?"var(--gold)":"var(--white)"}}>{e.username}{e.userId===user?.id?" (vos)":""}</div>
                <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:24,color:colors[i]}}>{e.totalPoints} pts</div>
                <div style={{fontSize:10,color:"var(--muted)",marginTop:2}}>🎯{e.exactPredictions} ✓{e.correctResults}</div>
              </div>:null;
            })}
          </div>}
          {/* Full list */}
          {globalLb.map((e,i)=><RankingRow key={e.userId} entry={e} currentUserId={user?.id} showTournaments={true}/>)}
        </div>
      }
    </div>}
  </div>;
}

// ─── PROFILE PAGE ─────────────────────────────────────────────────────────────
function ProfilePage({token,user,onUpdate,onGoToTournament}){
  const [stats,setStats]=useState([]);const[joinReqs,setJoinReqs]=useState([]);
  const [notifEmail,setNotifEmail]=useState(user?.emailNotifications??true);
  const [notifSummary,setNotifSummary]=useState(user?.emailMatchDaySummary??true);
  const [saving,setSaving]=useState(false);const[msg,setMsg]=useState("");
  useEffect(()=>{apiFetch("/tournaments/my-stats",{},token).then(setStats).catch(console.error);apiFetch("/tournaments/my-join-requests",{},token).then(setJoinReqs).catch(console.error);},[token]);
  async function saveNotif(){setSaving(true);try{await apiFetch("/auth/notifications",{method:"PUT",body:JSON.stringify({emailNotifications:notifEmail,emailMatchDaySummary:notifSummary})},token);setMsg("Guardado ✓");onUpdate&&onUpdate();}catch(e){}setSaving(false);}
  const sortedStats=[...stats].sort((a,b)=>b.totalPoints-a.totalPoints);
  return <div>
    <div className="page-header"><div className="page-title">MI PERFIL</div><div className="page-sub">{user?.email}</div></div>
    <div className="card" style={{maxWidth:480,marginBottom:28}}>
      <div style={{display:"flex",alignItems:"center",gap:16,marginBottom:20}}>
        <div style={{width:64,height:64,borderRadius:"50%",overflow:"hidden",border:"2px solid var(--gold)"}}><img src={user?.avatarUrl||`https://api.dicebear.com/7.x/avataaars/svg?seed=${user?.username}`} style={{width:"100%"}} alt=""/></div>
        <div><div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:24,color:"var(--gold)"}}>{user?.username}</div><div style={{fontSize:13,color:"var(--muted)"}}>{user?.email}</div>{user?.isSuperUser&&<span className="badge badge-gold" style={{marginTop:4}}>⭐ Super Usuario</span>}</div>
      </div>
      <div style={{borderTop:"1px solid var(--dark3)",paddingTop:20}}>
        <div style={{fontWeight:700,marginBottom:14}}>📧 Notificaciones</div>
        <div style={{display:"flex",flexDirection:"column",gap:10}}>
          {[["notifEmail",setNotifEmail,"⏰ Recordatorios","Cuando arranca un partido sin pronóstico"],["notifSummary",setNotifSummary,"📊 Resumen de fecha","Resultados y ranking al terminar la jornada"]].map(([,setter,t,d],i)=><div key={i} style={{display:"flex",alignItems:"center",justifyContent:"space-between",background:"var(--dark3)",borderRadius:10,padding:"12px 14px"}}>
            <div><div style={{fontWeight:600,fontSize:14}}>{t}</div><div style={{fontSize:12,color:"var(--muted)",marginTop:2}}>{d}</div></div>
            <Toggle on={i===0?notifEmail:notifSummary} onChange={setter}/>
          </div>)}
        </div>
        <button className="btn btn-gold btn-sm" style={{marginTop:12}} onClick={saveNotif} disabled={saving}>{saving?"...":"Guardar"}</button>
        {msg&&<div style={{color:"var(--green)",fontSize:12,marginTop:8}}>{msg}</div>}
      </div>
    </div>
    {joinReqs.filter(r=>r.status==="PENDING").length>0&&<div className="card" style={{marginBottom:24,borderColor:"rgba(45,107,228,.4)"}}>
      <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:18,color:"#7EB8F7",marginBottom:12}}>⏳ MIS SOLICITUDES</div>
      {joinReqs.map(r=><div key={r.id} className="stat-row"><div style={{flex:1}}><span style={{fontWeight:600}}>{r.tournament.name}</span></div><span className={`badge ${r.status==="APPROVED"?"badge-green":r.status==="REJECTED"?"badge-red":"badge-blue"}`}>{r.status==="PENDING"?"⏳ Pendiente":r.status==="APPROVED"?"✓ Aprobada":"✕ Rechazada"}</span></div>)}
    </div>}
    <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:22,color:"var(--gold)",marginBottom:14}}>MIS TORNEOS</div>
    <div style={{display:"flex",flexDirection:"column",gap:14}}>
      {sortedStats.map(s=><div key={s.tournamentId} className="stat-card">
        <div style={{display:"flex",alignItems:"flex-start",justifyContent:"space-between",flexWrap:"wrap",gap:8,marginBottom:14}}>
          <div><div style={{fontWeight:700,fontSize:17}}>{s.tournamentName}</div><div style={{display:"flex",gap:8,marginTop:6,flexWrap:"wrap"}}><span className="chip chip-gold">{s.isOwner?"👑 Creador":"👤 Miembro"}</span><span className="chip">{s.tournamentCode}</span></div></div>
          <button className="btn btn-ghost btn-sm" onClick={()=>onGoToTournament&&onGoToTournament(s)}>Ver ranking →</button>
        </div>
        <div style={{display:"grid",gridTemplateColumns:"repeat(auto-fill,minmax(100px,1fr))",gap:8,marginBottom:12}}>
          {[["🏆 Posición",`#${s.position}/${s.totalMembers}`,"var(--gold)"],["⭐ Puntos",`${s.totalPoints}pts`,"var(--white)"],["🎯 Exactos",s.exactPredictions,"#4CD98A"],["✓ Resultados",s.correctResultPredictions,"var(--muted)"]].map(([l,v,c])=><div key={l} style={{background:"var(--dark3)",borderRadius:8,padding:"10px 12px",textAlign:"center"}}><div style={{fontSize:10,color:"var(--muted)",marginBottom:4}}>{l}</div><div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:18,color:c}}>{v}</div></div>)}
        </div>
        <div style={{background:"var(--dark3)",borderRadius:8,padding:"8px 12px",display:"flex",alignItems:"center",gap:10}}>
          <span style={{fontSize:12,color:"var(--muted)"}}>Posición</span>
          <div style={{flex:1,background:"var(--dark)",borderRadius:4,height:6}}><div style={{height:"100%",borderRadius:4,background:"linear-gradient(90deg,var(--green),var(--gold))",width:`${Math.max(4,Math.round((1-(s.position-1)/Math.max(s.totalMembers-1,1))*100))}%`}}/></div>
          <span style={{fontSize:13,fontWeight:700,color:"var(--gold)"}}># {s.position}</span>
        </div>
      </div>)}
      {sortedStats.length===0&&<div style={{color:"var(--muted)",padding:20}}>No estás en ningún torneo todavía.</div>}
    </div>
  </div>;
}

// ─── GROUP STANDINGS PAGE ─────────────────────────────────────────────────────
function GroupStandingsPage({token,tournamentId,user}){
  const [standings,setStandings]=useState(null);
  const [loading,setLoading]=useState(true);
  useEffect(()=>{
    apiFetch("/matches/group-standings")
      .then(setStandings)
      .catch(console.error)
      .finally(()=>setLoading(false));
  },[]);

  if(loading)return <div style={{color:"var(--muted)",textAlign:"center",padding:60}}>Cargando tabla de posiciones...</div>;
  if(!standings)return <div style={{color:"var(--muted)",textAlign:"center",padding:40}}>No hay datos disponibles</div>;

  const groups=Object.keys(standings).sort();
  // Compute best thirds: take 3rd-place from each group (only if they played), sort by Pts/GD/GF
  const allThirds=groups.map(grp=>{const rows=standings[grp];return rows&&rows.length>=3?{...rows[2],group:grp}:null;}).filter(t=>t&&t.played>0).sort((a,b)=>b.pts-a.pts||b.gD-a.gD||b.gF-a.gF);
  const qualifiedThirdsIds=new Set(allThirds.slice(0,8).map(t=>t.team.id));

  return <div>
    <div className="page-header">
      <div className="page-title">📋 TABLA DE GRUPOS</div>
      <div className="page-sub">Posiciones de fase de grupos — se actualiza con cada resultado</div>
    </div>
    <div style={{display:"grid",gridTemplateColumns:"repeat(auto-fill,minmax(320px,1fr))",gap:16}}>
      {groups.map(grp=>{
        const rows=standings[grp];
        return <div key={grp} className="standings-group">
          <div className="standings-group-header">GRUPO {grp}</div>
          <table className="standings-table">
            <thead><tr>
              <th>EQUIPO</th>
              <th title="Jugados">PJ</th>
              <th title="Ganados">G</th>
              <th title="Empatados">E</th>
              <th title="Perdidos">P</th>
              <th title="Goles a favor">GF</th>
              <th title="Goles en contra">GC</th>
              <th title="Diferencia de goles">DG</th>
              <th title="Puntos">PTS</th>
            </tr></thead>
            <tbody>
              {rows.map((r,i)=><tr key={r.team.id}>
                <td style={{borderLeft:i===2&&qualifiedThirdsIds.has(r.team.id)?"3px solid rgba(245,200,66,.7)":undefined}}>
                  <div className="standings-team">
                    <span style={{fontSize:12,minWidth:18,textAlign:"center"}}>{i+1}</span>
                    {r.team.logoUrl
                      ? <img src={r.team.logoUrl} width={20} height={20} style={{objectFit:"contain"}} alt="" onError={e=>e.target.style.display="none"}/>
                      : <span style={{fontSize:16}}>{r.team.flagEmoji}</span>}
                    <span style={{fontWeight:600}}>{r.team.code}</span>
                    {i===2&&qualifiedThirdsIds.has(r.team.id)&&<span style={{fontSize:9,color:"var(--gold)",fontWeight:700}}>★</span>}
                  </div>
                </td>
                <td>{r.played}</td>
                <td style={{color:"#4CD98A"}}>{r.w}</td>
                <td style={{color:"var(--muted)"}}>{r.d}</td>
                <td style={{color:"var(--red)"}}>{r.l}</td>
                <td>{r.gF}</td>
                <td>{r.gA}</td>
                <td style={{color:r.gD>0?"#4CD98A":r.gD<0?"var(--red)":"var(--muted)"}}>{r.gD>0?"+":""}{r.gD}</td>
                <td><span className="standings-pts">{r.pts}</span></td>
              </tr>)}
            </tbody>
          </table>
        </div>;
      })}
    </div>

    {/* Best thirds section */}
    {allThirds.length>0&&<div style={{marginTop:28}}>
      <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:22,color:"var(--gold)",marginBottom:4}}>🏆 MEJORES TERCEROS</div>
      <div style={{fontSize:13,color:"var(--muted)",marginBottom:14}}>Clasifican los 8 mejores terceros de 12 grupos — <span style={{color:"var(--gold)",fontWeight:700}}>{Math.min(allThirds.length,8)} clasificados</span> hasta ahora</div>
      <div style={{display:"grid",gridTemplateColumns:"repeat(auto-fill,minmax(200px,1fr))",gap:10}}>
        {allThirds.map((t,i)=><div key={t.team.id} style={{background:"var(--dark2)",border:`1px solid ${i<8?"rgba(245,200,66,.5)":"var(--dark3)"}`,borderRadius:10,padding:"10px 14px",display:"flex",alignItems:"center",gap:10,opacity:i>=8?0.5:1}}>
          <span style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:20,color:i<8?"var(--gold)":"var(--muted)",minWidth:28}}>#{i+1}</span>
          {t.team.logoUrl?<img src={t.team.logoUrl} width={24} height={24} style={{objectFit:"contain"}} alt="" onError={e=>e.target.style.display="none"}/>:<span style={{fontSize:20}}>{t.team.flagEmoji}</span>}
          <div style={{flex:1}}>
            <div style={{fontWeight:700,fontSize:13}}>{t.team.code}</div>
            <div style={{fontSize:11,color:"var(--muted)"}}>Grupo {t.group} · {t.pts} pts · DG {t.gD>0?"+":""}{t.gD}</div>
          </div>
          {i<8?<span className="chip chip-green">✓</span>:<span className="chip">Fuera</span>}
        </div>)}
      </div>
    </div>}

    {/* Elimination bracket */}
    <div style={{marginTop:36}}>
      <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:22,color:"var(--gold)",marginBottom:4}}>⚡ FASE ELIMINATORIA</div>
      <div style={{fontSize:13,color:"var(--muted)",marginBottom:16}}>Bracket de eliminación directa — del Dieciseisavos a la Final</div>
      <BracketView token={token} tournamentId={tournamentId} user={user}/>
    </div>
  </div>;
}

// ─── TEAMS GALLERY PAGE ───────────────────────────────────────────────────────
function TeamsGalleryPage(){
  const [teams,setTeams]=useState([]);
  const [loading,setLoading]=useState(true);
  const [filter,setFilter]=useState("ALL");
  useEffect(()=>{
    apiFetch("/teams")
      .then(setTeams)
      .catch(console.error)
      .finally(()=>setLoading(false));
  },[]);

  const groups=["ALL",...["A","B","C","D","E","F","G","H","I","J","K","L"]];
  const filtered=filter==="ALL"?teams:teams.filter(t=>t.group===filter);

  return <div>
    <div className="page-header">
      <div className="page-title">🌍 EQUIPOS</div>
      <div className="page-sub">Los 48 equipos del Mundial 2026 — USA · Canadá · México</div>
    </div>
    <div className="tabs" style={{flexWrap:"wrap"}}>
      {groups.map(g=><button key={g} className={`tab ${filter===g?"active":""}`} onClick={()=>setFilter(g)}>{g==="ALL"?"Todos":"Grupo "+g}</button>)}
    </div>
    {loading
      ? <div style={{color:"var(--muted)",textAlign:"center",padding:40}}>Cargando equipos...</div>
      : <div className="teams-grid">
          {filtered.map(t=><div key={t.id} className="team-card">
            <div className="team-card-logo">
              {t.logoUrl
                ? <img src={t.logoUrl} width={48} height={48} style={{objectFit:"contain",filter:"drop-shadow(0 2px 4px rgba(0,0,0,.5))"}} alt={t.name} onError={e=>{e.target.style.display="none";e.target.nextSibling.style.display="block";}}/>
                : null}
              <span style={{fontSize:42,display:t.logoUrl?"none":"block"}}>{t.flagEmoji||"❓"}</span>
            </div>
            <div className="team-card-code">{t.code}</div>
            <div className="team-card-name">{t.name}</div>
            <div className="team-card-group">Grupo {t.group}</div>
          </div>)}
        </div>
    }
  </div>;
}

// ─── ADMIN PAGE ───────────────────────────────────────────────────────────────
function AdminPage({token}){
  const [view,setView]=useState("matches");
  const [apiData,setApiData]=useState(null);
  const [apiLoading,setApiLoading]=useState(false);
  const [matches,setMatches]=useState([]);
  const [teams,setTeams]=useState([]);
  const [users,setUsers]=useState([]);
  const [tourneys,setTourneys]=useState([]);
  const [loading,setLoading]=useState(true);
  const [search,setSearch]=useState("");
  const [selectedUser,setSelectedUser]=useState(null);
  const [userPreds,setUserPreds]=useState([]);
  const [stageFilter,setStageFilter]=useState("GROUP");
  const [msg,setMsg]=useState("");const[err,setErr]=useState("");
  // Match editing state
  const [editMatch,setEditMatch]=useState(null); // {match, mode: "result"|"reschedule"|"suspend"|"teams"}
  useEffect(()=>{loadData();},[view]);
  useEffect(()=>{apiFetch("/teams",{},token).then(setTeams).catch(console.error);},[token]);

  async function loadData(){
    setLoading(true);
    try{
      if(view==="matches"){const d=await apiFetch("/admin/matches",{},token);setMatches(d);}
      else if(view==="users"){const d=await apiFetch("/admin/users",{},token);setUsers(d);}
      else if(view==="tournaments"){const d=await apiFetch("/admin/tournaments",{},token);setTourneys(d);}
    }catch(e){}
    setLoading(false);
  }

  async function viewPreds(u){setSelectedUser(u);try{const d=await apiFetch(`/admin/users/${u.id}/predictions`,{},token);setUserPreds(d);}catch(e){}}
  async function toggleSU(u){try{await apiFetch(`/admin/users/${u.id}/superuser`,{method:"PUT",body:JSON.stringify({isSuperUser:!u.isSuperUser})},token);await loadData();}catch(e){alert(e.message);}}

  async function simulate(id){
    setMsg("");setErr("");
    try{await apiFetch(`/admin/matches/${id}/simulate`,{method:"POST"},token);setMsg(`Partido #${id} simulado ✓`);await loadData();}
    catch(e){setErr(e.message);}
  }
  async function simulateStage(stage){
    const labels={GROUP:"grupos",R16:"dieciseisavos",QF:"octavos",CUARTOS:"cuartos de final",SF:"semifinales",FINAL:"la final"};
    if(!confirm(`¿Simular ${labels[stage]||stage}?`))return;
    setMsg("");setErr("");
    try{const d=await apiFetch(`/admin/simulate-stage/${stage}`,{method:"POST"},token);setMsg(d.message);await loadData();}
    catch(e){setErr(e.message);}
  }
  async function advanceGroups(){
    if(!confirm("¿Clasificar los 32 mejores equipos a octavos de final?"))return;
    setMsg("");setErr("");
    try{const d=await apiFetch("/admin/simulate-advance-groups",{method:"POST"},token);setMsg(d.message);await loadData();}
    catch(e){setErr(e.message);}
  }

  const filteredMatches=matches.filter(m=>stageFilter==="ALL"?true:m.stage===stageFilter);
  const filteredUsers=users.filter(u=>u.username?.toLowerCase().includes(search.toLowerCase())||u.email?.toLowerCase().includes(search.toLowerCase()));

  // ── Edit match modal ──
  const [eHome,setEHome]=useState(0);const[eAway,setEAway]=useState(0);const[eWinner,setEWinner]=useState("");
  const [eDate,setEDate]=useState("");const[eReason,setEReason]=useState("");
  const [eHTeam,setEHTeam]=useState("");const[eATeam,setEATeam]=useState("");

  function openEdit(match,mode){
    setEditMatch({match,mode});
    if(mode==="result"){setEHome(match.homeScore??0);setEAway(match.awayScore??0);setEWinner(match.winner??"");}
    if(mode==="reschedule"){setEDate(fmtInput(match.scheduledAt));setEReason("");}
    if(mode==="suspend"){setEReason(match.suspensionReason??"");}
    if(mode==="teams"){setEHTeam(match.homeTeam?.id??"");setEATeam(match.awayTeam?.id??"");}
  }

  async function submitEdit(){
    if(!editMatch)return;
    setErr("");
    try{
      const {match,mode}=editMatch;
      if(mode==="result"){
        const draw=eHome===eAway&&match.stage!=="GROUP";
        if(draw&&!eWinner){setErr("Partido KO empatado: elegí el ganador");return;}
        await apiFetch(`/admin/matches/${match.id}/result`,{method:"PUT",body:JSON.stringify({homeScore:eHome,awayScore:eAway,decidedBy:draw?eWinner:null})},token);
      }
      if(mode==="reschedule")await apiFetch(`/admin/matches/${match.id}/reschedule`,{method:"PUT",body:JSON.stringify({newTime:new Date(eDate).toISOString(),reason:eReason||null})},token);
      if(mode==="suspend")await apiFetch(`/admin/matches/${match.id}/suspend`,{method:"PUT",body:JSON.stringify({reason:eReason})},token);
      if(mode==="reinstate")await apiFetch(`/admin/matches/${match.id}/reinstate`,{method:"PUT"},token);
      if(mode==="live")await apiFetch(`/admin/matches/${match.id}/live`,{method:"PUT"},token);
      if(mode==="teams")await apiFetch(`/admin/matches/${match.id}/teams`,{method:"PUT",body:JSON.stringify({homeTeamId:parseInt(eHTeam)||null,awayTeamId:parseInt(eATeam)||null})},token);
      setMsg("Guardado ✓");setEditMatch(null);await loadData();
    }catch(e){setErr(e.message);}
  }

  const MODES=["GROUP","R16","QF","CUARTOS","SF","3RD","FINAL","ALL"];
  const [apiView, setApiView]=useState(false);

  return <div>
    <div className="page-header"><div className="page-title">⭐ PANEL ADMIN</div><div className="page-sub">Gestión completa del sistema</div></div>

    <div style={{display:"flex",gap:16,marginBottom:20,flexWrap:"wrap"}}>
      {[["matches",matches.length||"—","PARTIDOS"],["users",users.length||"—","USUARIOS"],["tournaments",tourneys.length||"—","TORNEOS"]].map(([v,n,l])=><div key={v} className="card" style={{flex:1,minWidth:120,textAlign:"center",cursor:"pointer",borderColor:view===v&&!apiData?"var(--gold)":undefined}} onClick={()=>{setView(v);setApiData(null);}}><div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:32,color:view===v&&!apiData?"var(--gold)":"var(--white)"}}>{n}</div><div style={{fontSize:11,color:"var(--muted)"}}>{l}</div></div>)}
      <div className="card" style={{flex:1,minWidth:120,textAlign:"center",cursor:"pointer",borderColor:apiData?"var(--gold)":undefined}} onClick={async()=>{setApiLoading(true);try{const d=await apiFetch("/admin/apifootball/usage",{},token);setApiData(d);}catch(e){alert(e.message);}setApiLoading(false);}}>
        <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:32,color:apiData?"var(--gold)":"var(--white)"}}>{apiData?`${apiData.usedToday}/100`:"🌐"}</div>
        <div style={{fontSize:11,color:"var(--muted)"}}>API-FOOTBALL</div>
      </div>
    </div>

    {msg&&<div style={{color:"var(--green)",fontSize:13,marginBottom:12,background:"rgba(26,107,60,.1)",border:"1px solid var(--green)",borderRadius:8,padding:"8px 14px"}}>{msg}</div>}
    {err&&<div className="form-error" style={{marginBottom:12,background:"rgba(230,57,70,.1)",border:"1px solid var(--red)",borderRadius:8,padding:"8px 14px"}}>{err}</div>}

    {/* MATCHES VIEW */}
    {view==="matches"&&<div>
      <div style={{display:"flex",gap:10,marginBottom:8,flexWrap:"wrap",alignItems:"center"}}>
        <div className="tabs" style={{margin:0,flex:1}}>
          {MODES.map(s=><button key={s} className={`tab ${stageFilter===s?"active":""}`} onClick={()=>setStageFilter(s)}>{s==="ALL"?"Todos":STAGE_LABEL[s]||s}</button>)}
        </div>
      </div>
      <div style={{display:"flex",gap:6,flexWrap:"wrap",marginBottom:6}}>
        <span style={{fontSize:11,color:"var(--muted)",alignSelf:"center",marginRight:2}}>🎲 SIMULAR:</span>
        <button className="btn btn-orange btn-sm" onClick={()=>simulateStage("GROUP")}>Grupos</button>
        <button className="btn btn-ghost btn-sm" onClick={()=>simulateStage("R16")}>16avos</button>
        <button className="btn btn-ghost btn-sm" onClick={()=>simulateStage("QF")}>8avos</button>
        <button className="btn btn-ghost btn-sm" onClick={()=>simulateStage("CUARTOS")}>Cuartos</button>
        <button className="btn btn-ghost btn-sm" onClick={()=>simulateStage("SF")}>Semis</button>
        <button className="btn btn-ghost btn-sm" onClick={()=>simulateStage("FINAL")}>Final</button>
      </div>
      <div style={{overflowX:"auto"}}>
        <table className="admin-table">
          <thead><tr><th>#</th><th>PARTIDO</th><th>FECHA</th><th>FASE</th><th>ESTADO</th><th>RESULTADO</th><th>ACCIONES</th></tr></thead>
          <tbody>
            {filteredMatches.map(m=><tr key={m.id}>
              <td style={{color:"var(--muted)"}}>{m.matchNumber}</td>
              <td><div style={{fontWeight:600,display:"flex",alignItems:"center",gap:5,flexWrap:"wrap"}}>
                {m.homeTeam?<><TeamLogo team={m.homeTeam} size={18}/><span>{m.homeTeam.code}</span></>:<span style={{color:"var(--muted)"}}>TBD</span>}
                <span style={{color:"var(--muted)",margin:"0 2px"}}>vs</span>
                {m.awayTeam?<><TeamLogo team={m.awayTeam} size={18}/><span>{m.awayTeam.code}</span></>:<span style={{color:"var(--muted)"}}>TBD</span>}
              </div></td>
              <td style={{fontSize:12,color:"var(--muted)",whiteSpace:"nowrap"}}>{fmt(m.scheduledAt)}{m.originalScheduledAt&&<div style={{color:"var(--orange)",fontSize:10}}>Orig: {fmt(m.originalScheduledAt)}</div>}</td>
              <td><span className="chip">{m.stage} {m.group}</span></td>
              <td><span className={`status-badge status-${m.status}`}>{m.status}</span></td>
              <td>{m.status==="FINISHED"?<span style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:16,color:"var(--gold)"}}>{m.homeScore}–{m.awayScore}</span>:"—"}</td>
              <td>
                <div style={{display:"flex",gap:4,flexWrap:"wrap"}}>
                  <button className="btn btn-gold btn-sm" onClick={()=>openEdit(m,"result")}>📝 Resultado</button>
                  <button className="btn btn-ghost btn-sm" onClick={()=>openEdit(m,"reschedule")}>🕒 Hora</button>
                  {m.status!=="SUSPENDED"&&<button className="btn btn-orange btn-sm" onClick={()=>openEdit(m,"suspend")}>⛔ Suspender</button>}
                  {m.status==="SUSPENDED"&&<button className="btn btn-green btn-sm" onClick={()=>{setEditMatch({match:m,mode:"reinstate"});setTimeout(submitEdit,0);}}>↩ Reactivar</button>}
                  {m.status==="SCHEDULED"&&<button className="btn btn-blue btn-sm" onClick={()=>{setEditMatch({match:m,mode:"live"});setTimeout(()=>submitEdit(),0);}}>⚡ Live</button>}
                  {m.stage!=="GROUP"&&<button className="btn btn-ghost btn-sm" onClick={()=>openEdit(m,"teams")}>👥 Equipos</button>}
                  <button className="btn btn-ghost btn-sm" onClick={()=>simulate(m.id)} title="Resultado aleatorio">🎲</button>
                </div>
              </td>
            </tr>)}
          </tbody>
        </table>
        {loading&&<div style={{color:"var(--muted)",textAlign:"center",padding:24}}>Cargando...</div>}
      </div>
    </div>}

    {/* USERS VIEW */}
    {view==="users"&&<div>
      {selectedUser?<div>
        <div style={{display:"flex",alignItems:"center",gap:12,marginBottom:16}}>
          <button className="btn btn-ghost btn-sm" onClick={()=>setSelectedUser(null)}>← Volver</button>
          <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:20,color:"var(--gold)"}}>Pronósticos de {selectedUser.username}</div>
        </div>
        <div style={{overflowX:"auto"}}>
          <table className="admin-table">
            <thead><tr><th>TORNEO</th><th>PARTIDO</th><th>PRONÓSTICO</th><th>REAL</th><th>PTS</th></tr></thead>
            <tbody>{userPreds.map(p=><tr key={p.id}>
              <td style={{color:"var(--muted)",fontSize:11}}>{p.tournamentName}</td>
              <td>{p.match.home} vs {p.match.away}<br/><span style={{fontSize:10,color:"var(--muted)"}}>{p.match.stage} {p.match.group}</span></td>
              <td><strong>{p.predictedHomeScore}–{p.predictedAwayScore}</strong>{p.predictedWinner&&<span style={{fontSize:11,color:"var(--muted)"}}> →{p.predictedWinner}</span>}</td>
              <td>{p.match.status==="FINISHED"?`${p.match.homeScore}–${p.match.awayScore}`:"—"}</td>
              <td>{p.isCalculated?<span className={`badge ${p.pointsEarned>0?"badge-gold":"badge-muted"}`}>{p.pointsEarned}pts</span>:"—"}</td>
            </tr>)}</tbody>
          </table>
          {userPreds.length===0&&<div style={{color:"var(--muted)",textAlign:"center",padding:24}}>Sin pronósticos</div>}
        </div>
      </div>:<div>
        <input className="form-input" placeholder="🔍 Buscar usuario..." value={search} onChange={e=>setSearch(e.target.value)} style={{marginBottom:16}}/>
        <div style={{overflowX:"auto"}}>
          <table className="admin-table">
            <thead><tr><th>#</th><th>USUARIO</th><th>EMAIL</th><th>ROL</th><th>TORNEOS</th><th>ACCIONES</th></tr></thead>
            <tbody>{filteredUsers.map(u=><tr key={u.id}>
              <td style={{color:"var(--muted)"}}>{u.id}</td>
              <td><strong>{u.username}</strong></td>
              <td style={{color:"var(--muted)",fontSize:11}}>{u.email}</td>
              <td>{u.isSuperUser?<span className="badge badge-gold">⭐ Admin</span>:<span className="badge badge-muted">Usuario</span>}</td>
              <td>{u.tournamentCount}</td>
              <td><div style={{display:"flex",gap:6}}>
                <button className="btn btn-ghost btn-sm" onClick={()=>viewPreds(u)}>Ver pronóst.</button>
                <button className={`btn btn-sm ${u.isSuperUser?"btn-red":"btn-ghost"}`} onClick={()=>toggleSU(u)}>{u.isSuperUser?"Quitar admin":"Dar admin"}</button>
              </div></td>
            </tr>)}</tbody>
          </table>
          {loading&&<div style={{color:"var(--muted)",textAlign:"center",padding:24}}>Cargando...</div>}
        </div>
      </div>}
    </div>}

    {/* TOURNAMENTS VIEW */}
    {view==="tournaments"&&<div style={{overflowX:"auto"}}>
      <table className="admin-table">
        <thead><tr><th>NOMBRE</th><th>CÓDIGO</th><th>DUEÑO</th><th>MIEMBROS</th><th>ACCESO</th><th>PUNTOS ACTIVOS</th></tr></thead>
        <tbody>{tourneys.map(t=><tr key={t.id}>
          <td><strong>{t.name}</strong></td>
          <td><code style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:16,color:"var(--gold)",letterSpacing:2}}>{t.code}</code></td>
          <td style={{fontSize:12}}>{t.owner?.username}</td>
          <td>{t.memberCount}</td>
          <td>{t.requiresApproval?<span className="badge badge-blue">🛡️</span>:<span className="badge badge-muted">Libre</span>}</td>
          <td style={{fontSize:11,color:"var(--muted)"}}>{[t.enableExactScore&&`🎯${t.pointsExactScore}`,t.enableCorrectResult&&`✓${t.pointsCorrectResult}`,t.enableKOWinner&&`🏆${t.pointsCorrectWinnerKO}`].filter(Boolean).join(" · ") || "—"}</td>
        </tr>)}</tbody>
      </table>
    </div>}


    {/* API-FOOTBALL PANEL */}
    {apiData&&<div>
      <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:22,color:"var(--gold)",marginBottom:16}}>🌐 API-FOOTBALL — PRESUPUESTO DIARIO</div>
      {/* Usage bar */}
      <div className="card" style={{marginBottom:20}}>
        <div style={{display:"flex",justifyContent:"space-between",alignItems:"center",marginBottom:12}}>
          <div>
            <div style={{fontWeight:700,fontSize:16}}>Requests usados hoy — {apiData.dateKey}</div>
            <div style={{fontSize:13,color:"var(--muted)",marginTop:2}}>{apiData.isEnabled?"✅ API activa":"❌ API desactivada — configurá tu API key en appsettings.json"}</div>
          </div>
          <div style={{textAlign:"right"}}>
            <div style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:36,color:apiData.usedToday>80?"var(--red)":apiData.usedToday>60?"var(--orange)":"var(--gold)"}}>{apiData.usedToday}<span style={{fontSize:20,color:"var(--muted)"}}>/100</span></div>
            <div style={{fontSize:12,color:"var(--muted)"}}>Límite seguro: {apiData.safeLimit}</div>
          </div>
        </div>
        <div style={{background:"var(--dark)",borderRadius:8,height:12,overflow:"hidden",marginBottom:16}}>
          <div style={{height:"100%",borderRadius:8,background:apiData.usedToday>80?"var(--red)":apiData.usedToday>60?"var(--orange)":"var(--green)",width:`${Math.min(100,apiData.usedToday)}%`,transition:"width .5s"}}/>
        </div>
        <div style={{display:"flex",gap:8,flexWrap:"wrap",alignItems:"center",marginBottom:12}}>
          <div className="toggle-wrap">
            <Toggle on={apiData.isEnabled} onChange={async(v)=>{
              setApiLoading(true);
              try{await apiFetch("/admin/apifootball/enabled",{method:"PUT",body:JSON.stringify({enabled:v})},token);
              const u=await apiFetch("/admin/apifootball/usage",{},token);setApiData(u);
              setMsg(v?"API-Football activada ✓":"API-Football desactivada");
              }catch(e){setErr(e.message);}setApiLoading(false);
            }}/>
            <span style={{fontSize:14,fontWeight:600}}>{apiData.isEnabled?"API-Football activa":"API-Football desactivada"}</span>
          </div>
        </div>
        <div style={{display:"flex",gap:8,flexWrap:"wrap"}}>
          <button className="btn btn-gold btn-sm" disabled={!apiData.canMakeRequests||apiLoading} onClick={async()=>{setApiLoading(true);try{const d=await apiFetch("/admin/apifootball/sync-fixtures?force=true",{method:"POST"},token);setMsg(d.message);setErr(d.success?"":d.message);const u=await apiFetch("/admin/apifootball/usage",{},token);setApiData(u);}catch(e){setErr(e.message);}setApiLoading(false);}}>
            {apiLoading?"...":"🔄 Sync Fixtures Completo (1 req)"}
          </button>
          <button className="btn btn-ghost btn-sm" disabled={!apiData.canMakeRequests||apiLoading} onClick={async()=>{setApiLoading(true);try{const d=await apiFetch("/admin/apifootball/sync-finished",{method:"POST"},token);setMsg(d.message+` — ${d.changes?.length||0} cambios`);const u=await apiFetch("/admin/apifootball/usage",{},token);setApiData(u);}catch(e){setErr(e.message);}setApiLoading(false);}}>
            {apiLoading?"...":"✓ Rescatar Resultados Faltantes (1 req)"}
          </button>
          <button className="btn btn-blue btn-sm" disabled={!apiData.canMakeRequests||apiLoading} onClick={async()=>{setApiLoading(true);try{const d=await apiFetch("/admin/apifootball/debug-leagues",{},token);setMsg("Ligas encontradas: "+JSON.stringify(d.leagues?.map(l=>l.id+":"+l.name),null,2));const u=await apiFetch("/admin/apifootball/usage",{},token);setApiData(u);}catch(e){setErr(e.message);}setApiLoading(false);}}>
            {apiLoading?"...":"🔍 Buscar League ID correcto (1 req)"}
          </button>
          <button className="btn btn-ghost btn-sm" onClick={async()=>{const d=await apiFetch("/admin/apifootball/usage",{},token);setApiData(d);}}>↻ Refrescar</button>
        </div>
      </div>
      {/* How it works */}
      <div className="card" style={{marginBottom:20,background:"rgba(26,107,60,.08)",borderColor:"rgba(26,107,60,.3)"}}>
        <div style={{fontWeight:700,marginBottom:10,color:"var(--gold)"}}>📋 Estrategia de uso automático</div>
        <div style={{fontSize:13,color:"var(--muted)",lineHeight:2}}>
          <div>🔄 <strong style={{color:"var(--white)"}}>1 req/día</strong> — Sync completo de fixtures a las 05:00 UTC (horarios, logos, equipos KO)</div>
          <div>✅ <strong style={{color:"var(--white)"}}>1 req por partido</strong> — El sistema espera que el partido termine (kickoff + 110 min) y recién ahí consulta el resultado</div>
          <div>🔁 <strong style={{color:"var(--white)"}}>Reintento automático</strong> — Si el partido sigue en juego (descuento largo), reintenta cada 5 min hasta 4 veces</div>
          <div>🎯 <strong style={{color:"var(--white)"}}>Ejemplo: partido 15:30 → consulta a las 17:20 hs</strong></div>
          <div style={{marginTop:8,padding:"8px 12px",background:"rgba(245,200,66,.08)",borderRadius:8,color:"var(--gold)"}}>⚡ Peor caso día de grupos (8 partidos): <strong>1 + 8 = 9 requests</strong>. Quedan ~76 para acciones manuales.</div>
        </div>
      </div>
      {/* Recent calls log */}
      <div style={{fontWeight:700,marginBottom:10}}>Últimas llamadas a la API</div>
      <div style={{overflowX:"auto"}}>
        <table className="admin-table">
          <thead><tr><th>HORA</th><th>ENDPOINT</th><th>PARAMS</th><th>STATUS</th><th>RESTANTES</th><th>ERROR</th></tr></thead>
          <tbody>
            {(apiData.recentCalls||[]).map((c,i)=><tr key={i}>
              <td style={{fontSize:11,color:"var(--muted)",whiteSpace:"nowrap"}}>{new Date(c.calledAt).toLocaleTimeString("es-AR")}</td>
              <td><code style={{fontSize:12,color:"var(--gold)"}}>{c.endpoint}</code></td>
              <td style={{fontSize:11,color:"var(--muted)",maxWidth:200,overflow:"hidden",textOverflow:"ellipsis"}}>{c.parameters||"—"}</td>
              <td><span className={`badge ${c.responseStatus===200?"badge-green":"badge-red"}`}>{c.responseStatus||"ERR"}</span></td>
              <td>{c.remainingFromHeader>=0?<span style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:16,color:c.remainingFromHeader<20?"var(--red)":"var(--white)"}}>{c.remainingFromHeader}</span>:"—"}</td>
              <td style={{fontSize:11,color:"var(--red)",maxWidth:150,overflow:"hidden",textOverflow:"ellipsis"}}>{c.errorMessage||"—"}</td>
            </tr>)}
          </tbody>
        </table>
        {(!apiData.recentCalls||apiData.recentCalls.length===0)&&<div style={{color:"var(--muted)",textAlign:"center",padding:20}}>Sin llamadas hoy todavía</div>}
      </div>
    </div>}

    {/* EDIT MATCH MODAL */}
    {editMatch&&editMatch.mode!=="reinstate"&&editMatch.mode!=="live"&&<div className="overlay" onClick={()=>setEditMatch(null)}>
      <div className="modal" onClick={e=>e.stopPropagation()}>
        <div className="modal-title">
          {editMatch.mode==="result"&&"📝 CARGAR RESULTADO"}
          {editMatch.mode==="reschedule"&&"🕒 REPROGRAMAR PARTIDO"}
          {editMatch.mode==="suspend"&&"⛔ SUSPENDER PARTIDO"}
          {editMatch.mode==="teams"&&"👥 ASIGNAR EQUIPOS"}
        </div>
        <div style={{marginBottom:16,fontSize:14,display:"flex",alignItems:"center",gap:8,flexWrap:"wrap"}}>
          {editMatch.match.homeTeam
            ?<><TeamLogo team={editMatch.match.homeTeam} size={22}/><span style={{fontWeight:600}}>{editMatch.match.homeTeam.name}</span><span style={{color:"var(--muted)"}}>vs</span><TeamLogo team={editMatch.match.awayTeam} size={22}/><span style={{fontWeight:600}}>{editMatch.match.awayTeam?.name||"TBD"}</span></>
            :<span style={{color:"var(--muted)"}}>{`Partido #${editMatch.match.matchNumber} — ${editMatch.match.stage} ${editMatch.match.group}`}</span>}
        </div>

        {editMatch.mode==="result"&&<>
          <div className="form-group">
            <label className="form-label">Resultado (90 minutos)</label>
            <div style={{display:"flex",alignItems:"center",gap:12,marginTop:8}}>
              <div style={{textAlign:"center",flex:1}}>
                <div style={{fontSize:12,color:"var(--muted)",marginBottom:4}}>{editMatch.match.homeTeam?.code||"LOCAL"}</div>
                <input type="number" min="0" max="30" className="score-input" style={{width:72,height:52,fontSize:28}} value={eHome} onChange={e=>setEHome(parseInt(e.target.value)||0)}/>
              </div>
              <span style={{fontFamily:"'Bebas Neue',sans-serif",fontSize:28,color:"var(--muted)"}}>—</span>
              <div style={{textAlign:"center",flex:1}}>
                <div style={{fontSize:12,color:"var(--muted)",marginBottom:4}}>{editMatch.match.awayTeam?.code||"VISITANTE"}</div>
                <input type="number" min="0" max="30" className="score-input" style={{width:72,height:52,fontSize:28}} value={eAway} onChange={e=>setEAway(parseInt(e.target.value)||0)}/>
              </div>
            </div>
          </div>
          {editMatch.match.stage!=="GROUP"&&eHome===eAway&&<div className="form-group">
            <label className="form-label">Empate en 90' — ¿Quién clasifica?</label>
            <div style={{display:"flex",gap:8,marginTop:8}}>
              <button className={`adv-btn ${eWinner==="HOME"?"selected":""}`} onClick={()=>setEWinner("HOME")} style={{display:"flex",alignItems:"center",gap:6}}><TeamLogo team={editMatch.match.homeTeam} size={20}/>{editMatch.match.homeTeam?.code||"LOCAL"}</button>
              <button className={`adv-btn ${eWinner==="AWAY"?"selected":""}`} onClick={()=>setEWinner("AWAY")} style={{display:"flex",alignItems:"center",gap:6}}><TeamLogo team={editMatch.match.awayTeam} size={20}/>{editMatch.match.awayTeam?.code||"VISITANTE"}</button>
            </div>
          </div>}
        </>}

        {editMatch.mode==="reschedule"&&<>
          <div className="form-group">
            <label className="form-label">Nueva fecha y hora (UTC)</label>
            <input type="datetime-local" className="form-input" value={eDate} onChange={e=>setEDate(e.target.value)}/>
            <div style={{fontSize:11,color:"var(--muted)",marginTop:4}}>Hora actual del partido: {fmt(editMatch.match.scheduledAt)}</div>
          </div>
          <div className="form-group">
            <label className="form-label">Motivo (opcional)</label>
            <input className="form-input" placeholder="Ej: Condiciones climáticas adversas" value={eReason} onChange={e=>setEReason(e.target.value)}/>
          </div>
        </>}

        {editMatch.mode==="suspend"&&<>
          <div style={{background:"rgba(244,164,24,.1)",border:"1px solid rgba(244,164,24,.3)",borderRadius:8,padding:"12px 14px",marginBottom:16,fontSize:13,color:"var(--orange)"}}>⚠️ Suspender bloquea todos los pronósticos de este partido. Los puntos no se calculan.</div>
          <div className="form-group">
            <label className="form-label">Motivo de suspensión</label>
            <input className="form-input" placeholder="Ej: Lluvia intensa, problemas en el estadio..." value={eReason} onChange={e=>setEReason(e.target.value)}/>
          </div>
        </>}

        {editMatch.mode==="teams"&&<>
          <div style={{fontSize:13,color:"var(--muted)",marginBottom:16}}>Asigná los equipos a este partido de fase eliminatoria.</div>
          <div className="form-group">
            <label className="form-label">Equipo local</label>
            <select className="form-input" value={eHTeam} onChange={e=>setEHTeam(e.target.value)}>
              <option value="">-- Sin asignar --</option>
              {teams.map(t=><option key={t.id} value={t.id}>{t.flagEmoji} {t.name} ({t.code})</option>)}
            </select>
          </div>
          <div className="form-group">
            <label className="form-label">Equipo visitante</label>
            <select className="form-input" value={eATeam} onChange={e=>setEATeam(e.target.value)}>
              <option value="">-- Sin asignar --</option>
              {teams.map(t=><option key={t.id} value={t.id}>{t.flagEmoji} {t.name} ({t.code})</option>)}
            </select>
          </div>
        </>}

        {err&&<div className="form-error" style={{marginBottom:12}}>{err}</div>}
        <div style={{display:"flex",gap:12}}>
          <button className="btn btn-gold" onClick={submitEdit}>Confirmar</button>
          <button className="btn btn-ghost" onClick={()=>setEditMatch(null)}>Cancelar</button>
        </div>
      </div>
    </div>}
  </div>;
}

// ─── MAIN APP ─────────────────────────────────────────────────────────────────
export default function App(){
  const [token,setToken]=useState(()=>localStorage.getItem("token")||"");
  const [user,setUser]=useState(null);
  const [page,setPage]=useState("matches");
  const [activeTournament,setActiveTournament]=useState(()=>{try{return JSON.parse(localStorage.getItem("tournament")||"null");}catch{return null;}});
  const [donateLink,setDonateLink]=useState("");

  const loadMe=useCallback(async()=>{if(!token)return;try{const u=await apiFetch("/auth/me",{},token);setUser(u);}catch{setToken("");localStorage.removeItem("token");}},[token]);
  useEffect(()=>{loadMe();},[loadMe]);
  useEffect(()=>{apiFetch("/config").then(d=>setDonateLink(d.donateLink||"")).catch(()=>{});},[]);

  function handleAuth(t){localStorage.setItem("token",t);setToken(t);}
  function handleLogout(){localStorage.removeItem("token");localStorage.removeItem("tournament");setToken("");setUser(null);setActiveTournament(null);}
  function handleSelectTournament(t){setActiveTournament(t);localStorage.setItem("tournament",JSON.stringify(t));setPage("matches");}
  function handleGoToTournament(s){const t={id:s.tournamentId,name:s.tournamentName,code:s.tournamentCode,ownerId:s.ownerId,predictionLockMinutes:60};setActiveTournament(t);localStorage.setItem("tournament",JSON.stringify(t));setPage("ranking");}

  if(!token)return <><style>{css}</style><AuthPage onAuth={handleAuth}/></>;

  const navItems=[["matches","⚽ Partidos"],["standings","📋 Tabla"],["tournaments","🏆 Torneos"],["ranking","📊 Ranking"],["profile","👤 Perfil"],...(user?.isSuperUser?[["admin","⭐ Admin"]]:[])];

  return <>
    <style>{css}</style>
    <div className="app">
      <nav className="nav">
        <div className="nav-logo">⚽ <span>PRODE</span> MUNDIAL 2026</div>
        <div className="nav-actions">
          {activeTournament&&<span style={{fontSize:12,color:"var(--gold)",fontFamily:"'Bebas Neue',sans-serif",letterSpacing:2}}>🏆 {activeTournament.name}</span>}
          {donateLink&&<a href={donateLink} target="_blank" rel="noreferrer" className="btn btn-ghost btn-sm" style={{color:"#009EE3",borderColor:"rgba(0,158,227,.3)"}}>☕ Donar</a>}
          {user&&<button className="btn btn-ghost btn-sm" onClick={()=>setPage("profile")}>{user.username}</button>}
          <button className="btn btn-ghost btn-sm" onClick={handleLogout}>Salir</button>
        </div>
      </nav>
      <div style={{background:"var(--dark2)",borderBottom:"1px solid var(--dark3)",padding:"0 24px",overflowX:"auto"}}>
        <div style={{maxWidth:1200,margin:"0 auto",display:"flex"}}>
          {navItems.map(([p,l])=><button key={p} onClick={()=>setPage(p)} style={{padding:"14px 18px",background:"none",border:"none",cursor:"pointer",color:page===p?"var(--gold)":"var(--muted)",fontFamily:"'DM Sans',sans-serif",fontWeight:600,fontSize:14,whiteSpace:"nowrap",borderBottom:page===p?"2px solid var(--gold)":"2px solid transparent",transition:"all .2s"}}>{l}</button>)}
        </div>
      </div>
      <main className="main">
        <DonateBanner link={donateLink}/>
        {page==="matches"&&<MatchesPage token={token} tournamentId={activeTournament?.id} tournament={activeTournament} user={user}/>}
        {page==="standings"&&<GroupStandingsPage token={token} tournamentId={activeTournament?.id} user={user}/>}
        {page==="tournaments"&&<TournamentsPage token={token} user={user} activeTournament={activeTournament} onSelectTournament={handleSelectTournament}/>}
        {page==="ranking"&&<LeaderboardPage token={token} user={user}/>}
        {page==="profile"&&<ProfilePage token={token} user={user} onUpdate={loadMe} onGoToTournament={handleGoToTournament}/>}
        {page==="admin"&&user?.isSuperUser&&<AdminPage token={token}/>}
      </main>
      <footer style={{background:"var(--dark2)",borderTop:"1px solid var(--dark3)",padding:"20px 24px",textAlign:"center",color:"var(--muted)",fontSize:12}}>
        ⚽ Prode Mundial 2026 · USA · Canadá · México · Hecho por TRONKY
      </footer>
    </div>
  </>;
}
