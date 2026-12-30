# Attribution
- Map data © OpenStreetMap contributors, available under the Open Database License 1.0 (https://www.openstreetmap.org/copyright). `Game/Assets/StreamingAssets/World` is a derived database under the same licence.
- Building outlines that OpenStreetMap lacks come from Microsoft Global ML Building Footprints (https://github.com/microsoft/GlobalMLBuildingFootprints), Open Data Commons Open Database License 1.0.
- Building heights around Suchitra come from Google Open Buildings 2.5D Temporal, 2023 (https://sites.research.google/gr/open-buildings/temporal/), Creative Commons Attribution 4.0 International. They were averaged per building and rounded to whole storeys.
- Street photographs by KartaView contributors (https://kartaview.org), Creative Commons Attribution-ShareAlike 4.0 International, and by Mapillary contributors (https://www.mapillary.com), Creative Commons Attribution-ShareAlike 4.0 International, were looked at to model Suchitra, Kompally, Pet Basheerabad, the Bowenpally highway and the roads to and through Alwal. None of them is in the game or in this repository.
- The colours, storeys and kind of front of 1,216 buildings were read by eye from single Mapillary and KartaView photographs (both CC BY-SA 4.0). `Game/Assets/StreamingAssets/World/fronts.txt` gives the id of the photograph for each of them (https://www.mapillary.com/app/?pKey=<id>, or `kartaview:<sequence>_<picture>` for https://kartaview.org); that file is shared under the same licence. Every other house front is an estimate.
- Heights of the ground: Copernicus DEM GLO-30, produced using Copernicus WorldDEM-30 © DLR e.V. 2010-2014 and © Airbus Defence and Space GmbH 2014-2018, provided under COPERNICUS by the European Union and ESA; all rights reserved.
- Photographs of auto-rickshaws in Hyderabad on Wikimedia Commons (Creative Commons Attribution and Attribution-ShareAlike, among them "Auto rickshaw at Hyatt Hyderabad Gachibowli" and "Auto Rikshaw in Hyderabad") were looked at to model the front of the autos. None of them is in the game or in this repository.
- Materials, skies, and street props from Poly Haven (https://polyhaven.com), CC0. Exact asset ids are listed in `tools/fetch-assets.mjs`.
- People from the Microsoft Rocketbox Avatar Library (https://github.com/microsoft/Microsoft-Rocketbox), MIT License, Copyright (c) Microsoft Corporation. Re-posed, re-toned and decimated by `art/blender/people.py`; posed and recast as statues by `art/blender/statues.py`.
- The auto-rickshaws, city bus, truck, bus shelter, traffic signals, carts and all code are original to this project. Trees are built here from photographed Poly Haven twigs.
- Vehicle, street, animal, railway and weather sounds are synthesised at runtime by `RideAudio.cs` and `StreetSound.cs`. No sound recordings or music are included.
- The Chowrastha logo, icon and interface pictures come from the design kit that ManishAdithya supplied for this game.
- Fonts, all under the SIL Open Font License 1.1, from Google Fonts: Anek Telugu (Copyright 2021 The Anek Project Authors, https://github.com/EkType/Anek) and Hind Guntur (Copyright (c) 2015 Indian Type Foundry). Liberation Sans comes with the text system of Unity. The licence texts are in `docs/licenses`.
- Many shop names on signs are invented. Real places carry their real names, in plain lettering or in lettering and colours that resemble their usual boards, taken from OpenStreetMap or from street photos that ManishAdithya looked up. Those names belong to their owners, no logos are used, and none of them endorses this project.
- For the road from Suchitra to Alwal, ManishAdithya also looked up street views in Google Maps. They were looked at for building shapes, colours, walls and shop names. No picture or part of one is in the game or in this repository.
- The hand-built places were modelled by eye from those photos. No photo or part of one is in the game or in this repository.
- The website shows lighter copies of some of these models: the player motorcycle by drydoctoregg, the cars and scooter from the list below (CC BY 4.0), a rider from Microsoft Rocketbox (MIT), and the auto-rickshaw of this project. It draws them with three.js (https://threejs.org), MIT License, Copyright © 2010-2026 three.js authors, and reads them with meshoptimizer (https://github.com/zeux/meshoptimizer), MIT License, Copyright (c) 2016-2026 Arseny Kapoulkine.

## Models under Creative Commons Attribution 4.0
Licence: https://creativecommons.org/licenses/by/4.0/. All were cut apart, simplified, recoloured and rebuilt for the game by the scripts in `art/blender`. Badges the scripts recognise were removed, but others may remain. The same list is in `art/licensed.json`.

| Used for | Model | Author |
|---|---|---|
| Water tank | [Overhead Water tank](https://sketchfab.com/3d-models/overhead-water-tank-1745c92e50b441c6bf6588e11cdba538) | [Pixel_Monster](https://sketchfab.com/ar.jethin) |
| Rider's hands | [Male Hand](https://sketchfab.com/3d-models/male-hand-26b30d91fa114254a8defeca49042434) | [Lassi Kaukonen](https://sketchfab.com/thesidekick) |
| SUV | [Indian car scorpio 3d model for free](https://sketchfab.com/3d-models/indian-car-scorpio-3d-model-for-free-4905188a9985423db9c9b67ec97a7c29) | [Gouravsuthar](https://sketchfab.com/Gouravsuthar) |
| Van | [Suzuki Carry Minivan](https://sketchfab.com/3d-models/suzuki-carry-minivan-5c0007c0c6ed4d298b8c80646efa09d2) | [ProPolyModels](https://sketchfab.com/ProPolyModels) |
| Second SUV | [2015 Hyundai Tucson](https://sketchfab.com/3d-models/2015-hyundai-tucson-7674a3bd168a451daf73fc0a33d39589) | [razor24](https://sketchfab.com/razor24) |
| Classic motorcycle | [Honda CB400F](https://sketchfab.com/3d-models/honda-cb400f-9b7e13eb4cf64ba7892db88a179f591d) | [james_phan](https://sketchfab.com/james_phan) |
| Motorcycle | [Pulsar 135 Ls 2](https://sketchfab.com/3d-models/pulsar-135-ls-2-accbf2048c9344718791588b70d2ebf8) | [e-restrepo1114](https://sketchfab.com/EmanuelRestrepoVelez) |
| Pickup | [suzuki carry 2019](https://sketchfab.com/3d-models/suzuki-carry-2019-b0b1956002d04f06ad972151ef82a13c) | [Designuel](https://sketchfab.com/Designuel) |
| Scooter | [VESPA](https://sketchfab.com/3d-models/vespa-bf3699774a564ecb9671146281859b41) | [Stéphane Agullo](https://sketchfab.com/sa3d) |
| Cow | [Cow frame test](https://sketchfab.com/3d-models/cow-frame-test-c5782e43dcf442718a25b49bed00f582) | [Nyilonelycompany](https://sketchfab.com/Nyilonelycompany) |
| Player motorcycle, 125 cc motorcycle | [125cc Naked Motorcycle](https://sketchfab.com/3d-models/125cc-naked-motorcycle-c8c2a4c00c464c99969b1fc7503b14d2) | [drydoctoregg](https://sketchfab.com/drydoctoregg) |
| Sedan | [Suzuki Esteem 1998](https://sketchfab.com/3d-models/suzuki-esteem-1998-d0ef65285179484191b75602d67804a1) | [Artem P](https://sketchfab.com/temp0.crazy) |
| Small bus | [Bus PAZ](https://sketchfab.com/3d-models/bus-paz-e36f7c642f344eaa849db4c0312ef7e2) | [slavashatrovoy](https://sketchfab.com/slavashatrovoy) |
| Hatchback | [Maruti suzuki wagon r](https://sketchfab.com/3d-models/maruti-suzuki-wagon-r-e6a63979813c4ee8953a740f05aa3d9e) | [Gouravsuthar](https://sketchfab.com/Gouravsuthar) |
| Third SUV | [Generic SUV - Low poly model](https://sketchfab.com/3d-models/generic-suv-low-poly-model-2866efdfa943484391ef8313768e074d) | [Daniel Zhabotinsky](https://sketchfab.com/DanielZhabotinsky) |
| Second hatchback | [Modern Hatchback - Low Poly model](https://sketchfab.com/3d-models/modern-hatchback-low-poly-model-055ff8a21b8d4d279debca089e2fafcd) | [Daniel Zhabotinsky](https://sketchfab.com/DanielZhabotinsky) |
| Second sedan | [Generic sedan 2010 - Low poly model](https://sketchfab.com/3d-models/generic-sedan-2010-low-poly-model-7fd6e15785fa4aa9bfd6e31eb7c97ba6) | [Daniel Zhabotinsky](https://sketchfab.com/DanielZhabotinsky) |
| Scooter | [TVS Jupiter Grande Scooter](https://sketchfab.com/3d-models/tvs-jupiter-grande-scooter-ec06d06938f24660bb244712ac82f1ad) | [Shyam Barange](https://sketchfab.com/shyam11) |
