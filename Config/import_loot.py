from pathlib import Path
import json,sys,openpyxl
root=Path(__file__).resolve().parent
book=openpyxl.load_workbook(root/'Loot.xlsx',read_only=True)
items=[]
drops=[]
ids=set()
def number(v):
    if type(v)!=int or not 1<=v<=100000: raise ValueError(v)
    return v
for key,name,icon,limit in book['Items'].iter_rows(min_row=2,values_only=True):
    key=number(int(str(key)))
    if key in ids or not name or icon not in ['chip','vial','card']: raise ValueError(key)
    ids.add(key)
    items.append(dict(id=key,title=name,icon=icon,limit=number(limit)))
for enemy,key,p,lo,hi in book['Drops'].iter_rows(min_row=2,values_only=True):
    key=int(str(key))
    if enemy not in ('melee','ranged') or key not in ids or not 0<=p<=1 or number(lo)>number(hi): raise ValueError(key)
    drops.append(dict(ranged=enemy=='ranged',id=key,chance=p,low=lo,high=hi))
if {d['ranged'] for d in drops}!={False,True}: raise ValueError('Missing enemy')
out=Path(sys.argv[1])/'Assets/Resources/Loot.json'
out.write_text(json.dumps(dict(items=items,drops=drops),ensure_ascii=False,indent=2),encoding='utf8')
print(out)
