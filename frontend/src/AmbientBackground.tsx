export default function AmbientBackground({ paused }: { paused: boolean }) {
  return <svg className={`ambient-background${paused ? ' paused' : ''}`} viewBox="0 0 1600 1000"
    preserveAspectRatio="xMidYMid slice" aria-hidden="true" focusable="false">
    <defs>
      <radialGradient id="ambient-blue-haze">
        <stop stopColor="#8094c8" stopOpacity=".5" /><stop offset=".55" stopColor="#39486e" stopOpacity=".25" /><stop offset="1" stopColor="#39486e" stopOpacity="0" />
      </radialGradient>
      <radialGradient id="ambient-warm-haze">
        <stop stopColor="#bb936e" stopOpacity=".35" /><stop offset=".6" stopColor="#69513f" stopOpacity=".15" /><stop offset="1" stopColor="#69513f" stopOpacity="0" />
      </radialGradient>
      <radialGradient id="ambient-star-glow">
        <stop stopColor="#f0ede3" stopOpacity=".65" /><stop offset=".3" stopColor="#f0ede3" stopOpacity=".2" /><stop offset="1" stopColor="#f0ede3" stopOpacity="0" />
      </radialGradient>
    </defs>
    <g className="ambient-nebula">
      <ellipse cx="1240" cy="170" rx="720" ry="460" fill="url(#ambient-blue-haze)" />
      <ellipse cx="230" cy="780" rx="650" ry="490" fill="url(#ambient-blue-haze)" />
      <ellipse cx="1440" cy="850" rx="520" ry="400" fill="url(#ambient-warm-haze)" />
    </g>
    <g className="ambient-stars far">
      <g id="ambient-far-tile">
        <circle cx="64" cy="92" r=".8" /><circle cx="147" cy="447" r=".6" /><circle cx="205" cy="176" r=".9" />
        <circle cx="287" cy="793" r=".7" /><circle cx="342" cy="326" r=".8" /><circle cx="398" cy="581" r=".6" />
        <circle cx="455" cy="48" r=".9" /><circle cx="506" cy="708" r=".7" /><circle cx="568" cy="432" r=".8" />
        <circle cx="619" cy="119" r=".6" /><circle cx="677" cy="949" r=".9" /><circle cx="724" cy="378" r=".7" />
        <circle cx="779" cy="681" r=".8" /><circle cx="824" cy="62" r=".6" /><circle cx="883" cy="489" r=".9" />
        <circle cx="937" cy="227" r=".7" /><circle cx="990" cy="804" r=".8" /><circle cx="1043" cy="441" r=".6" />
        <circle cx="1109" cy="959" r=".9" /><circle cx="1162" cy="315" r=".7" /><circle cx="1218" cy="627" r=".8" />
        <circle cx="1274" cy="91" r=".6" /><circle cx="1331" cy="816" r=".9" /><circle cx="1387" cy="524" r=".7" />
        <circle cx="1441" cy="238" r=".8" /><circle cx="1504" cy="713" r=".6" /><circle cx="1560" cy="398" r=".9" />
        <circle cx="93" cy="922" r=".7" /><circle cx="362" cy="975" r=".8" /><circle cx="862" cy="903" r=".6" />
        <circle cx="1127" cy="156" r=".9" /><circle cx="1479" cy="964" r=".7" />
        <circle cx="48" cy="554" r=".7" /><circle cx="175" cy="310" r=".9" /><circle cx="253" cy="961" r=".6" />
        <circle cx="329" cy="154" r=".8" /><circle cx="410" cy="466" r=".7" /><circle cx="533" cy="261" r=".9" />
        <circle cx="597" cy="842" r=".6" /><circle cx="681" cy="713" r=".8" /><circle cx="758" cy="25" r=".7" />
        <circle cx="851" cy="561" r=".9" /><circle cx="919" cy="973" r=".6" /><circle cx="1018" cy="132" r=".8" />
        <circle cx="1087" cy="721" r=".7" /><circle cx="1204" cy="390" r=".9" /><circle cx="1293" cy="583" r=".6" />
        <circle cx="1408" cy="37" r=".8" /><circle cx="1463" cy="878" r=".7" /><circle cx="1579" cy="179" r=".9" />
      </g>
      <use href="#ambient-far-tile" x="1600" />
    </g>
    <g className="ambient-stars mid">
      <g id="ambient-mid-tile">
        <circle cx="98" cy="248" r="1.2" /><circle cx="183" cy="604" r="1.5" /><circle cx="274" cy="47" r="1.1" />
        <circle cx="367" cy="734" r="1.4" /><circle cx="452" cy="390" r="1.2" /><circle cx="547" cy="909" r="1.6" />
        <circle cx="638" cy="529" r="1.1" /><circle cx="719" cy="174" r="1.5" /><circle cx="803" cy="786" r="1.2" />
        <circle cx="898" cy="334" r="1.4" /><circle cx="976" cy="648" r="1.1" /><circle cx="1067" cy="88" r="1.6" />
        <circle cx="1155" cy="472" r="1.2" /><circle cx="1249" cy="918" r="1.5" /><circle cx="1342" cy="273" r="1.1" />
        <circle cx="1434" cy="653" r="1.4" /><circle cx="1522" cy="124" r="1.2" /><circle cx="1572" cy="851" r="1.5" />
        <circle cx="83" cy="763" r="1.7" /><circle cx="306" cy="493" r="1.3" /><circle cx="571" cy="54" r="1.8" />
        <circle cx="694" cy="872" r="1.4" /><circle cx="861" cy="201" r="1.6" /><circle cx="1035" cy="913" r="1.3" />
        <circle cx="1288" cy="498" r="1.7" /><circle cx="1461" cy="372" r="1.4" />
      </g>
      <use href="#ambient-mid-tile" x="1600" />
    </g>
    <g className="ambient-stars near">
      <g id="ambient-near-tile">
        <circle cx="480" cy="195" r="2" /><circle cx="985" cy="366" r="1.8" /><circle cx="1386" cy="430" r="1.9" />
        <circle cx="835" cy="894" r="2" /><circle cx="730" cy="615" r="1.8" /><circle cx="210" cy="675" r="2.3" />
        <circle cx="480" cy="195" r="9" fill="url(#ambient-star-glow)" /><circle cx="985" cy="366" r="8" fill="url(#ambient-star-glow)" />
        <circle cx="657" cy="756" r="12" fill="url(#ambient-star-glow)" /><circle cx="74" cy="444" r="13" fill="url(#ambient-star-glow)" />
      </g>
      <use href="#ambient-near-tile" x="1600" /><use href="#ambient-near-tile" y="1000" /><use href="#ambient-near-tile" x="1600" y="1000" />
    </g>
    <g className="ambient-stars near reverse">
      <g id="ambient-near-counter-tile">
        <circle cx="1140" cy="76" r="2.3" /><circle cx="648" cy="278" r="2.2" /><circle cx="430" cy="862" r="2.4" />
        <circle cx="1188" cy="744" r="2.2" /><circle cx="1044" cy="537" r="2.1" /><circle cx="1540" cy="936" r="1.9" />
        <circle cx="1188" cy="744" r="7" fill="url(#ambient-star-glow)" /><circle cx="289" cy="338" r="4" fill="url(#ambient-star-glow)" />
        <circle cx="1287" cy="215" r="10" fill="url(#ambient-star-glow)" /><circle cx="1452" cy="682" r="8" fill="url(#ambient-star-glow)" />
      </g>
      <use href="#ambient-near-counter-tile" x="1600" /><use href="#ambient-near-counter-tile" y="1000" /><use href="#ambient-near-counter-tile" x="1600" y="1000" />
    </g>
  </svg>;
}
