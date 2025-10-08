/*
Simple version: "Write an UPDATE statement to change the payer name
from 'ABC Insurance' to 'ABC Health Insurance' in the 
payerlist table."

Slightly more detailed: "In our payerlist table, we need to update 
the payer name for payer_id 12345 from 'Old Name' to 
'New Name'. Write the SQL statement to do this."

If you want to test a bit more thinking: "A payer has rebranded. 
How would you change all records with payer_name 
'Acme Corp' to 'Acme Healthcare Inc' in the payerlist table."
*/

CREATE TABLE [dbo].[LUPayerList](
	[PayerID] [varchar](10) NOT NULL,
	[PayerName] [nvarchar](255) NOT NULL,
	[Source] [nvarchar](255) NOT NULL
) 

