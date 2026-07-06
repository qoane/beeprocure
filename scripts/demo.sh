#!/bin/bash
B=http://localhost:5000/api
H='-H Content-Type:application/json'
step(){ echo; echo "=== $1 ==="; }

step "1. Requester creates a M45,000 requisition and submits it"
REQ=$(curl -s $H -H "X-Demo-User: thabo.m" -H "X-Demo-Role: Requester" -X POST $B/requisitions \
  -d '{"title":"Network monitoring equipment","department":"ICT","justification":"Replace end-of-life probes","totalAmount":45000,"budgetLine":"ICT-CAP-04","dataJson":null}')
RID=$(echo $REQ | python3 -c "import sys,json;print(json.load(sys.stdin)['id'])")
curl -s $H -H "X-Demo-User: thabo.m" -H "X-Demo-Role: Requester" -X POST $B/requisitions/$RID/submit | python3 -m json.tool

step "2. LIVE CONFIG CHANGE: lower the CFO threshold from M50,000 to M30,000"
CFO_RULE=$(curl -s $B/admin/rules | python3 -c "import sys,json;[print(r['id']) for r in json.load(sys.stdin) if 'CFO' in r['requiredRole']]")
curl -s $H -H "X-Demo-User: admin" -H "X-Demo-Role: Administrator" -X PUT $B/admin/rules/$CFO_RULE \
  -d '{"name":"CFO approval above M30,000","entityType":"Requisition","field":"TotalAmount","operator":"GreaterThanOrEqual","value":30000,"requiredRole":"CFO","stepOrder":3,"escalationHours":48,"escalationRole":null,"isActive":true}' \
  | python3 -c "import sys,json;r=json.load(sys.stdin);print('Rule now:',r['name'],'| threshold =',r['value'])"

step "3. Same M45,000 requisition submitted again -> CFO step now appears"
REQ2=$(curl -s $H -H "X-Demo-User: thabo.m" -H "X-Demo-Role: Requester" -X POST $B/requisitions \
  -d '{"title":"Network monitoring equipment (batch 2)","department":"ICT","justification":"Second batch","totalAmount":45000,"budgetLine":"ICT-CAP-04","dataJson":null}')
RID2=$(echo $REQ2 | python3 -c "import sys,json;print(json.load(sys.stdin)['id'])")
curl -s $H -X POST -H "X-Demo-User: thabo.m" -H "X-Demo-Role: Requester" $B/requisitions/$RID2/submit | python3 -m json.tool

step "4. Approvals flow through the chain (LineManager -> ProcurementManager -> CFO)"
for ROLE in LineManager ProcurementManager CFO; do
  TASK=$(curl -s -H "X-Demo-Role: $ROLE" $B/requisitions/tasks | python3 -c "
import sys,json
ts=[t for t in json.load(sys.stdin) if t['requisitionId']=='$RID2']
print(ts[0]['taskId'] if ts else '')")
  [ -z "$TASK" ] && continue
  curl -s $H -H "X-Demo-User: $ROLE.user" -H "X-Demo-Role: $ROLE" \
    -X POST $B/requisitions/$RID2/tasks/$TASK/approve -d '{"comments":"Approved"}' \
    | python3 -c "import sys,json;r=json.load(sys.stdin);print('$ROLE approved ->',r['status'],'| workflow:',r['workflow'])"
done

step "4b. Wrong role tries to action a step it does not own"
REQ3=$(curl -s $H -H "X-Demo-User: t" -H "X-Demo-Role: Requester" -X POST $B/requisitions -d '{"title":"Test","department":"ICT","justification":"x","totalAmount":45000,"budgetLine":"B","dataJson":null}')
RID3=$(echo $REQ3 | python3 -c "import sys,json;print(json.load(sys.stdin)['id'])")
curl -s $H -X POST -H "X-Demo-Role: Requester" $B/requisitions/$RID3/submit > /dev/null
TASK3=$(curl -s -H "X-Demo-Role: LineManager" $B/requisitions/tasks | python3 -c "
import sys,json
ts=[t for t in json.load(sys.stdin) if t['requisitionId']=='$RID3'];print(ts[0]['taskId'] if ts else '')")
curl -s $H -H "X-Demo-User: intern" -H "X-Demo-Role: Requester" -X POST $B/requisitions/$RID3/tasks/$TASK3/approve -d '{}' | python3 -m json.tool

step "5. Tender published -> email + SMS notifications fire to all active suppliers"
TDR=$(curl -s $H -H "X-Demo-User: palesa.k" -H "X-Demo-Role: ProcurementManager" -X POST $B/tenders \
  -d "{\"title\":\"Supply of laptops and accessories\",\"description\":\"As per spec\",\"method\":\"Rfq\",\"closesAt\":\"$(date -u -d '+8 seconds' +%Y-%m-%dT%H:%M:%SZ)\"}")
TID=$(echo $TDR | python3 -c "import sys,json;print(json.load(sys.stdin)['id'])")
curl -s -X POST -H "X-Demo-User: palesa.k" -H "X-Demo-Role: ProcurementManager" $B/tenders/$TID/publish > /dev/null
echo "Notification log (latest 4):"
curl -s $B/notifications | python3 -c "
import sys,json
for n in json.load(sys.stdin)[:4]: print(f\"  [{n['channel']}] -> {n['recipient']}: {n['body'][:70]}...\")"

step "6. Supplier submits a SEALED bid"
SUP=$(curl -s $B/suppliers | python3 -c "import sys,json;print(json.load(sys.stdin)[0]['id'])")
curl -s $H -X POST $B/tenders/$TID/bids -d "{\"supplierId\":\"$SUP\",\"amount\":812500.00,\"technicalResponse\":\"Dell Latitude 5550, 3yr onsite warranty\"}" | python3 -m json.tool

step "7. THE TRUST MOMENT: Procurement Manager tries to peek at bids before opening"
curl -s -H "X-Demo-User: palesa.k" -H "X-Demo-Role: ProcurementManager" $B/tenders/$TID/bids | python3 -m json.tool

step "7b. Even trying to run the opening before the deadline is blocked"
curl -s -X POST -H "X-Demo-User: palesa.k" -H "X-Demo-Role: ProcurementManager" $B/tenders/$TID/open | python3 -m json.tool

step "8. Deadline passes... controlled bid opening by authorized official"
sleep 9
curl -s -X POST -H "X-Demo-User: palesa.k" -H "X-Demo-Role: ProcurementManager" $B/tenders/$TID/open | python3 -m json.tool

step "9. Auditor reviews the trail (latest 8 entries)"
curl -s $B/audit | python3 -c "
import sys,json
for a in json.load(sys.stdin)[:8]: print(f\"  {a['timestamp'][11:19]} {a['actor']:<22} {a['action']:<28} {a['details'][:60]}\")"
