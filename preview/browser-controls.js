(function(){
const checks=[];const q=id=>document.getElementById(id);const check=(name,f)=>{try{if(!f())throw Error('assertion');checks.push({name,pass:true})}catch{checks.push({name,pass:false})}};
const count=n=>q('count').textContent===n+' items';
check('initial render',()=>count(7));
check('title compact',()=>getComputedStyle(document.querySelector('h1')).fontSize==='12px'&&!document.querySelector('header p')&&document.querySelector('header #search')!==null);
check('capture categories',()=>{q('capturesTab').click();return count(3)});
check('game filter',()=>{q('game').value='Orbit Circuit';q('game').dispatchEvent(new Event('change'));return count(1)});
check('row keyboard focus preserved',()=>{const b=document.querySelector('.card');b.focus();b.click();return document.activeElement===b&&q('inspectorRef').textContent.startsWith('fixture://steam/')});
check('detail dialog',()=>{q('openDetail').click();const open=q('detail').open;q('closeDetail').click();return open&&!q('detail').open});
check('search empty',()=>{q('clear').click();q('search').value='missing';q('search').dispatchEvent(new Event('input'));return count(0)});
check('settings invalid held',()=>{q('settingsBtn').click();q('entries').value='2';q('images').value='3';q('settingsForm').requestSubmit();const held=q('settings').open&&q('settingsError').textContent.includes('Check limits');q('cancel').click();return held});
check('settings valid apply',()=>{q('clear').click();q('settingsBtn').click();q('steam').checked=false;q('days').value='2';q('settingsForm').requestSubmit();return !q('settings').open&&count(3)});
check('viewport no horizontal overflow',()=>document.documentElement.scrollWidth<=innerWidth);
check('neutral palette',()=>getComputedStyle(document.body).backgroundColor==='rgb(32, 32, 32)');
const result=document.createElement('pre');result.id='fixture-result';result.textContent=JSON.stringify(checks);document.body.append(result)
})();
