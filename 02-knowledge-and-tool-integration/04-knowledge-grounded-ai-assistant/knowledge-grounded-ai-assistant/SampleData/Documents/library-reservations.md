# Library reservation API

Alex Morgan built an API so volunteers at the fictional Alder Library could reserve a book before a pickup shift. The service used C# and .NET to check the reservation rules and reject overlapping pickup slots.

## Book availability

Alex used PostgreSQL to store book availability and reservation windows. The API checked the availability table before confirming each pickup.

## Packaging

Alex used Docker to package the library reservation API so library volunteers could run the same build at each branch. The image included the API and its runtime. The database ran separately.
