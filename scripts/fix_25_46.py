"""Fix D38999 insert arrangements 25-46 / 25-47 (J46 / J47): 46 contacts = 40 x #20, 4 x #16, 2 x #8 coax.
The DB had 44 (coax cavities left out). Sources that agree:
  Amphenol Aerospace MIL-DTL-38999 catalog (insert arrangement table, 25-46 / 25-47: 46 = 40 #20, 4 #16, 2 #8 CX)
  Amphenol Socapex MIL-DTL-38999 catalogue (25-46 / 25-47, J46 / J47: 46 = 40 #20, 4 #16, 2 #8)
  Souriau 8D catalog (25-46: 46 contacts)
Every other D38999 layout total in the DB matched the Socapex table."""
import sqlite3, os
c = sqlite3.connect(os.path.join(os.path.dirname(__file__), "..", "Data", "connectors.db"))
src = "; contact count per Amphenol Aerospace and Amphenol Socapex 38999 catalogs (25-46/25-47 = 40 #20, 4 #16, 2 #8 coax)"
where = "part_number glob 'D38999/[0-9][0-9]*J4[67][PSHJAB]*' and contact_count = 44"
n = c.execute(f"select count(*) from connectors where {where}").fetchone()[0]
c.execute(f"""update connectors set contact_count = 46, contact_size = '8; 16; 20', compatible_contact_sizes = '8; 16; 20',
              verified_source = coalesce(verified_source,'') || ? where {where}""", (src,))
c.commit()
print("updated", n)
print(c.execute("select part_number, contact_count, compatible_contact_sizes from connectors where part_number='D38999/26WJ46SN'").fetchone())
