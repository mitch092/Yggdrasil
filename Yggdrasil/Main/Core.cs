using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Yggdrasil.Json;

namespace Yggdrasil.Main
{
    public static partial class Core
    {
        /// <summary>
        /// Every family a monster could belong to.
        /// </summary>
        public enum FamilyType : byte
        {
            Slime = 1,
            Dragon = 2,
            Nature = 3,
            Beast = 4,
            Material = 5,
            Demon = 6,
            Undead = 7,
            Boss = 8
        }

        /// <summary>
        /// Every rank a monster could belong to. The ranks increment from G, all the way up to X. Any is used for deserializing syntheses json recipes that can use Any rank.
        /// </summary>
        public enum RankType : byte
        {
            G = 1,
            F = 2,
            E = 3,
            D = 4,
            C = 5,
            B = 6,
            A = 7,
            S = 8,
            X = 9,
            Any = 10,
        }

        /// <summary>
        /// The locations of every monster that can be scouted.
        /// </summary>
        public const string MonsterLocationsJsonString = """
            [
              {
                "monster_id": 433,
                "monster": "Abominable Showman",
                "monster_identifier": "abominable-showman",
                "locations": [
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 443,
                "monster": "Abracadabrador",
                "monster_identifier": "abracadabrador",
                "locations": [
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 594,
                "monster": "Admirer",
                "monster_identifier": "admirer",
                "locations": [
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 107,
                "monster": "Airbagon",
                "monster_identifier": "airbagon",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Lower Echelon",
                    "location_identifier": "circle-of-fortitude-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Lower Echelon",
                    "location_identifier": "circle-of-temper-lower-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 289,
                "monster": "Angel Slime",
                "monster_identifier": "angel-slime",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 108,
                "monster": "Antguzzler",
                "monster_identifier": "antguzzler",
                "locations": [
                  {
                    "location": "Circle of Conquest - Lower Echelon",
                    "location_identifier": "circle-of-conquest-lower-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Terrestria",
                    "location_identifier": "terrestria",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 488,
                "monster": "Archdemon",
                "monster_identifier": "archdemon",
                "locations": [
                  {
                    "location": "Conqueror's Keep",
                    "location_identifier": "conquerors-keep",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 398,
                "monster": "Armoured Scorpion",
                "monster_identifier": "armoured-scorpion",
                "locations": [
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": true
                  }
                ]
              },
              {
                "monster_id": 109,
                "monster": "Armoured Wartoise",
                "monster_identifier": "armoured-wartoise",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Lower Echelon",
                    "location_identifier": "circle-of-fortitude-lower-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 111,
                "monster": "Awebergine",
                "monster_identifier": "awebergine",
                "locations": [
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 301,
                "monster": "Bag o' Tricks",
                "monster_identifier": "bag-o-tricks",
                "locations": [
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Grimglow Cave",
                    "location_identifier": "grimglow-cave",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 114,
                "monster": "Bagworm",
                "monster_identifier": "bagworm",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Lower Echelon",
                    "location_identifier": "circle-of-indulgence-lower-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 407,
                "monster": "Baleen Mage",
                "monster_identifier": "baleen-mage",
                "locations": [
                  {
                    "location": "Aamon's Sanctum",
                    "location_identifier": "aamons-sanctum",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 115,
                "monster": "Bambooligan",
                "monster_identifier": "bambooligan",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 116,
                "monster": "Bantamweight",
                "monster_identifier": "bantamweight",
                "locations": [
                  {
                    "location": "Terrestria",
                    "location_identifier": "terrestria",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 117,
                "monster": "Beleth",
                "monster_identifier": "beleth",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 332,
                "monster": "Beshemoth Slime",
                "monster_identifier": "beshemoth-slime",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 118,
                "monster": "Blinkster",
                "monster_identifier": "blinkster",
                "locations": [
                  {
                    "location": "Caverns of Conflagration",
                    "location_identifier": "caverns-of-conflagration",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Hotcake Heap",
                    "location_identifier": "hotcake-heap",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "The Watchtower",
                    "location_identifier": "the-watchtower",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 487,
                "monster": "Bloodbonnet",
                "monster_identifier": "assassin-circle",
                "locations": [
                  {
                    "location": "Battenburg",
                    "location_identifier": "battenburg",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 295,
                "monster": "Bodkin Fletcher",
                "monster_identifier": "bodkin-fletcher",
                "locations": [
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Grimglow Cave",
                    "location_identifier": "grimglow-cave",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 514,
                "monster": "Bone Idol",
                "monster_identifier": "bone-idol",
                "locations": [
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Dragonspate",
                    "location_identifier": "dragonspate",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 121,
                "monster": "Bongo Drongo",
                "monster_identifier": "bongo-drongo",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Lower Echelon",
                    "location_identifier": "circle-of-temper-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 124,
                "monster": "Briny Bronco",
                "monster_identifier": "briny-bronco",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 308,
                "monster": "Brollygagger",
                "monster_identifier": "brollygagger",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 307,
                "monster": "Brownie",
                "monster_identifier": "brownie",
                "locations": [
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 103,
                "monster": "Bubble Slime",
                "monster_identifier": "bubble-slime",
                "locations": [
                  {
                    "location": "Circle of Conquest - Lower Echelon",
                    "location_identifier": "circle-of-conquest-lower-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 128,
                "monster": "Bunicorn",
                "monster_identifier": "bunicorn",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Lower Echelon",
                    "location_identifier": "circle-of-indulgence-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Terrestria",
                    "location_identifier": "terrestria",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 129,
                "monster": "Cactiball",
                "monster_identifier": "cactiball",
                "locations": [
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 419,
                "monster": "Calypso King",
                "monster_identifier": "calypso-king",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 130,
                "monster": "Candy Cat",
                "monster_identifier": "candy-cat",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Lower Echelon",
                    "location_identifier": "circle-of-indulgence-lower-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 131,
                "monster": "Cannibox",
                "monster_identifier": "cannibox",
                "locations": [
                  {
                    "location": "Barbatos's Bastion",
                    "location_identifier": "barbatoss-bastion",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Battenburg",
                    "location_identifier": "battenburg",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Cradle of Corruption - Upper Level",
                    "location_identifier": "circle-of-corruption-upper-level",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Desserted Dungeon",
                    "location_identifier": "desserted-dungeon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Fort Nox",
                    "location_identifier": "fort-nox",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Grimglow Cave",
                    "location_identifier": "grimglow-cave",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Hotcake Heap",
                    "location_identifier": "hotcake-heap",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "House of Shifting Sands",
                    "location_identifier": "house-of-shifting-sands",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Sepulchre of Flames",
                    "location_identifier": "sepulchre-of-flames",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 132,
                "monster": "Cannonbrawler",
                "monster_identifier": "cannonbrawler",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Lower Echelon",
                    "location_identifier": "circle-of-fortitude-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 133,
                "monster": "Capsichum",
                "monster_identifier": "capsichum",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Lower Echelon",
                    "location_identifier": "circle-of-indulgence-lower-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Terrestria",
                    "location_identifier": "terrestria",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 394,
                "monster": "Carnivine",
                "monster_identifier": "carnivine",
                "locations": [
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 276,
                "monster": "Cauldragon",
                "monster_identifier": "cauldragon",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": true
                  }
                ]
              },
              {
                "monster_id": 420,
                "monster": "Cheater Cheetah",
                "monster_identifier": "cheater-cheetah",
                "locations": [
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Cradle of Corruption - Upper Level",
                    "location_identifier": "circle-of-corruption-upper-level",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "The Whispwoods",
                    "location_identifier": "the-whispwoods",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 293,
                "monster": "Chocolate Whisp",
                "monster_identifier": "chocolate-whisp",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 136,
                "monster": "Clockwork Cuckoo",
                "monster_identifier": "clockwork-cuckoo",
                "locations": [
                  {
                    "location": "Barbatos's Bastion",
                    "location_identifier": "barbatoss-bastion",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 329,
                "monster": "Cococoa Blobelisk",
                "monster_identifier": "cococoa-blobelisk",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 512,
                "monster": "Corpsickle",
                "monster_identifier": "corpsickle",
                "locations": [
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 404,
                "monster": "Cosmic Chimaera",
                "monster_identifier": "cosmic-chimaera",
                "locations": [
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "The Whispwoods",
                    "location_identifier": "the-whispwoods",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 570,
                "monster": "Crabber Dabber Doo",
                "monster_identifier": "crabber-dabber-doo",
                "locations": [
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 306,
                "monster": "Crabid",
                "monster_identifier": "crabid",
                "locations": [
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 138,
                "monster": "Croc-a-Bugle-Doo",
                "monster_identifier": "croc-a-bugle-doo",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Hotcake Heap",
                    "location_identifier": "hotcake-heap",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 336,
                "monster": "Crème Caraslime",
                "monster_identifier": "creme-caraslime",
                "locations": [
                  {
                    "location": "Battenburg",
                    "location_identifier": "battenburg",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 140,
                "monster": "Cumaulus",
                "monster_identifier": "cumaulus",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Lower Echelon",
                    "location_identifier": "circle-of-fortitude-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 331,
                "monster": "Cureslime",
                "monster_identifier": "cureslime",
                "locations": [
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 337,
                "monster": "Cyber Slime",
                "monster_identifier": "cyber-slime",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 314,
                "monster": "Cyclops",
                "monster_identifier": "cyclops",
                "locations": [
                  {
                    "location": "Terrestria",
                    "location_identifier": "terrestria",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": true
                  }
                ]
              },
              {
                "monster_id": 141,
                "monster": "Cyclown",
                "monster_identifier": "cyclown",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Lower Echelon",
                    "location_identifier": "circle-of-fortitude-lower-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Lower Echelon",
                    "location_identifier": "circle-of-temper-lower-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 142,
                "monster": "Damselfly",
                "monster_identifier": "damselfly",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Lower Echelon",
                    "location_identifier": "circle-of-conquest-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Lower Echelon",
                    "location_identifier": "circle-of-temper-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 451,
                "monster": "Dancing Flame",
                "monster_identifier": "dancing-flame",
                "locations": [
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Dragonspate",
                    "location_identifier": "dragonspate",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 428,
                "monster": "Dark Hare",
                "monster_identifier": "dark-hare",
                "locations": [
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 431,
                "monster": "Dark Sabrecat",
                "monster_identifier": "dark-sabrecat",
                "locations": [
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": true
                  }
                ]
              },
              {
                "monster_id": 144,
                "monster": "Dark Sabrecub",
                "monster_identifier": "dark-sabrecub",
                "locations": [
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 145,
                "monster": "Dark Slime",
                "monster_identifier": "dark-slime",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 146,
                "monster": "Dead Resident",
                "monster_identifier": "dead-resident",
                "locations": [
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 148,
                "monster": "Disfigurine",
                "monster_identifier": "disfigurine",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 297,
                "monster": "Drackolyte",
                "monster_identifier": "drackolyte",
                "locations": [
                  {
                    "location": "Aamon's Sanctum",
                    "location_identifier": "aamons-sanctum",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Barbatos's Bastion",
                    "location_identifier": "barbatoss-bastion",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Desserted Dungeon",
                    "location_identifier": "desserted-dungeon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Grimglow Cave",
                    "location_identifier": "grimglow-cave",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 149,
                "monster": "Dracky",
                "monster_identifier": "dracky",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Lower Echelon",
                    "location_identifier": "circle-of-fortitude-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Lower Echelon",
                    "location_identifier": "circle-of-indulgence-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Lower Echelon",
                    "location_identifier": "circle-of-temper-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Gleaming Grotto",
                    "location_identifier": "gleaming-grotto",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Terrestria",
                    "location_identifier": "terrestria",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 358,
                "monster": "Dragon Rider",
                "monster_identifier": "dragon-rider",
                "locations": [
                  {
                    "location": "Cradle of Corruption - Upper Level",
                    "location_identifier": "circle-of-corruption-upper-level",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 326,
                "monster": "Dragon Slime",
                "monster_identifier": "dragon-slime",
                "locations": [
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 150,
                "monster": "Dragonthorn",
                "monster_identifier": "dragonthorn",
                "locations": [
                  {
                    "location": "Terrestria",
                    "location_identifier": "terrestria",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 152,
                "monster": "Drake Slime",
                "monster_identifier": "drake-slime",
                "locations": [
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 313,
                "monster": "Drakularge",
                "monster_identifier": "drakularge",
                "locations": [
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 606,
                "monster": "Dullahan",
                "monster_identifier": "dullahan",
                "locations": [
                  {
                    "location": "Conqueror's Keep",
                    "location_identifier": "conquerors-keep",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 154,
                "monster": "Eggsoskeleton",
                "monster_identifier": "eggsoskeleton",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Lower Echelon",
                    "location_identifier": "circle-of-fortitude-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Fort Nox",
                    "location_identifier": "fort-nox",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "The Watchtower",
                    "location_identifier": "the-watchtower",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 155,
                "monster": "Erazor Blade",
                "monster_identifier": "erazor-blade",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 156,
                "monster": "Escudogre",
                "monster_identifier": "escudogre",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 459,
                "monster": "Face Invader",
                "monster_identifier": "face-invader",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 158,
                "monster": "Feralball",
                "monster_identifier": "feralball",
                "locations": [
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Lower Echelon",
                    "location_identifier": "circle-of-conquest-lower-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Lower Echelon",
                    "location_identifier": "circle-of-fortitude-lower-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Lower Echelon",
                    "location_identifier": "circle-of-indulgence-lower-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Terrestria",
                    "location_identifier": "terrestria",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 405,
                "monster": "Firebird",
                "monster_identifier": "firebird",
                "locations": [
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 160,
                "monster": "Firespirit",
                "monster_identifier": "firespirit",
                "locations": [
                  {
                    "location": "Circle of Temper - Lower Echelon",
                    "location_identifier": "circle-of-temper-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation",
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 449,
                "monster": "Firn Fiend",
                "monster_identifier": "firn-fiend",
                "locations": [
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 364,
                "monster": "Flapdragon",
                "monster_identifier": "flapdragon",
                "locations": [
                  {
                    "location": "Conqueror's Keep",
                    "location_identifier": "conquerors-keep",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 640,
                "monster": "Flutter Slime",
                "monster_identifier": "flutter-slime",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 455,
                "monster": "Flying Saucers",
                "monster_identifier": "flying-saucers",
                "locations": [
                  {
                    "location": "Battenburg",
                    "location_identifier": "battenburg",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 162,
                "monster": "Foo Dog",
                "monster_identifier": "foo-dog",
                "locations": [
                  {
                    "location": "Circle of Temper - Lower Echelon",
                    "location_identifier": "circle-of-temper-lower-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 406,
                "monster": "Fowl Beast",
                "monster_identifier": "fowl-beast",
                "locations": [
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "The Whispwoods",
                    "location_identifier": "the-whispwoods",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 281,
                "monster": "Freezing Fog",
                "monster_identifier": "freezing-fog",
                "locations": [
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Desserted Dungeon",
                    "location_identifier": "desserted-dungeon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 311,
                "monster": "Frolicker",
                "monster_identifier": "frolicker",
                "locations": [
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Desserted Dungeon",
                    "location_identifier": "desserted-dungeon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Sepulchre of Flames",
                    "location_identifier": "sepulchre-of-flames",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 441,
                "monster": "Fromage Fey",
                "monster_identifier": "fromage-fey",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 164,
                "monster": "Fromage Fray",
                "monster_identifier": "fromage-fray",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Lower Echelon",
                    "location_identifier": "circle-of-indulgence-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 165,
                "monster": "Funghoul",
                "monster_identifier": "funghoul",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Lower Echelon",
                    "location_identifier": "circle-of-conquest-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 580,
                "monster": "Gargoyle",
                "monster_identifier": "gargoyle",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 272,
                "monster": "Garuda",
                "monster_identifier": "garuda",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 355,
                "monster": "Gasbagon",
                "monster_identifier": "gasbagon",
                "locations": [
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "House of Shifting Sands",
                    "location_identifier": "house-of-shifting-sands",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Sepulchre of Flames",
                    "location_identifier": "sepulchre-of-flames",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 166,
                "monster": "Ghost",
                "monster_identifier": "ghost",
                "locations": [
                  {
                    "location": "Circle of Conquest - Lower Echelon",
                    "location_identifier": "circle-of-conquest-lower-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Lower Echelon",
                    "location_identifier": "circle-of-indulgence-lower-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Terrestria",
                    "location_identifier": "terrestria",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 626,
                "monster": "Gnumesis",
                "monster_identifier": "gnumesis",
                "locations": [
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": true
                  }
                ]
              },
              {
                "monster_id": 486,
                "monster": "Goobonce",
                "monster_identifier": "ice-breaker",
                "locations": [
                  {
                    "location": "Battenburg",
                    "location_identifier": "battenburg",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 347,
                "monster": "Goomulonimbus",
                "monster_identifier": "goomulonimbus",
                "locations": [
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": true
                  }
                ]
              },
              {
                "monster_id": 167,
                "monster": "Goonache Goodie",
                "monster_identifier": "goonache-goodie",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Lower Echelon",
                    "location_identifier": "circle-of-indulgence-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 568,
                "monster": "Graven Idol",
                "monster_identifier": "graven-idol",
                "locations": [
                  {
                    "location": "Conqueror's Keep",
                    "location_identifier": "conquerors-keep",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 168,
                "monster": "Great Sabrecub",
                "monster_identifier": "great-sabrecub",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Gleaming Grotto",
                    "location_identifier": "gleaming-grotto",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 427,
                "monster": "Greater Platypunk",
                "monster_identifier": "greater-platypunk",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 321,
                "monster": "Green Dragon",
                "monster_identifier": "green-dragon",
                "locations": [
                  {
                    "location": "Circle of Temper - Lower Echelon",
                    "location_identifier": "circle-of-temper-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": true
                  }
                ]
              },
              {
                "monster_id": 169,
                "monster": "Gremlin",
                "monster_identifier": "gremlin",
                "locations": [
                  {
                    "location": "Fort Nox",
                    "location_identifier": "fort-nox",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Hotcake Heap",
                    "location_identifier": "hotcake-heap",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 569,
                "monster": "Grillerpillar",
                "monster_identifier": "grillerpillar",
                "locations": [
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 480,
                "monster": "Grim Keeper",
                "monster_identifier": "grim-keeper",
                "locations": [
                  {
                    "location": "Barbatos's Bastion",
                    "location_identifier": "barbatoss-bastion",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 513,
                "monster": "Grim Rider",
                "monster_identifier": "grim-rider",
                "locations": [
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 310,
                "monster": "Grinferno",
                "monster_identifier": "grinferno",
                "locations": [
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 170,
                "monster": "Guaardvark",
                "monster_identifier": "guaardvark",
                "locations": [
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 316,
                "monster": "Harmour",
                "monster_identifier": "harmour",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Lower Echelon",
                    "location_identifier": "circle-of-fortitude-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": true
                  }
                ]
              },
              {
                "monster_id": 104,
                "monster": "Healslime",
                "monster_identifier": "healslime",
                "locations": [
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Lower Echelon",
                    "location_identifier": "circle-of-temper-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 367,
                "monster": "Heligator",
                "monster_identifier": "heligator",
                "locations": [
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 174,
                "monster": "Hell Niño",
                "monster_identifier": "hell-nino",
                "locations": [
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 173,
                "monster": "Hellbound Horror",
                "monster_identifier": "hellbound-horror",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Lower Echelon",
                    "location_identifier": "circle-of-fortitude-lower-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 550,
                "monster": "Hellspawn",
                "monster_identifier": "hellspawn",
                "locations": [
                  {
                    "location": "The Whispwoods",
                    "location_identifier": "the-whispwoods",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 489,
                "monster": "Hocus-Poker",
                "monster_identifier": "hocus-poker",
                "locations": [
                  {
                    "location": "Conqueror's Keep",
                    "location_identifier": "conquerors-keep",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 176,
                "monster": "Hooper Trooper",
                "monster_identifier": "hooper-trooper",
                "locations": [
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Sepulchre of Flames",
                    "location_identifier": "sepulchre-of-flames",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 471,
                "monster": "Hypothermion",
                "monster_identifier": "hypothermion",
                "locations": [
                  {
                    "location": "House of Shifting Sands",
                    "location_identifier": "house-of-shifting-sands",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 179,
                "monster": "Imp",
                "monster_identifier": "imp",
                "locations": [
                  {
                    "location": "Battenburg",
                    "location_identifier": "battenburg",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Desserted Dungeon",
                    "location_identifier": "desserted-dungeon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 286,
                "monster": "Iron Maiden",
                "monster_identifier": "iron-maiden",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Lower Echelon",
                    "location_identifier": "circle-of-indulgence-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": true
                  }
                ]
              },
              {
                "monster_id": 180,
                "monster": "Jailcat",
                "monster_identifier": "jailcat",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Grimglow Cave",
                    "location_identifier": "grimglow-cave",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Sepulchre of Flames",
                    "location_identifier": "sepulchre-of-flames",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 288,
                "monster": "Jinkster",
                "monster_identifier": "jinkster",
                "locations": [
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Fort Nox",
                    "location_identifier": "fort-nox",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 182,
                "monster": "Jumping Jackal",
                "monster_identifier": "jumping-jackal",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 183,
                "monster": "Khalamari Kid",
                "monster_identifier": "khalamari-kid",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Terrestria",
                    "location_identifier": "terrestria",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 185,
                "monster": "Killerpillar",
                "monster_identifier": "killerpillar",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Terrestria",
                    "location_identifier": "terrestria",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 330,
                "monster": "King Bubble Slime",
                "monster_identifier": "king-bubble-slime",
                "locations": [
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 345,
                "monster": "King Slick Slime",
                "monster_identifier": "king-slick-slime",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": true
                  }
                ]
              },
              {
                "monster_id": 474,
                "monster": "Kisser",
                "monster_identifier": "kisser",
                "locations": [
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 478,
                "monster": "Knight Errant",
                "monster_identifier": "knight-errant",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": true
                  }
                ]
              },
              {
                "monster_id": 187,
                "monster": "Komodo",
                "monster_identifier": "komodo",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Lower Echelon",
                    "location_identifier": "circle-of-indulgence-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Terrestria",
                    "location_identifier": "terrestria",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 188,
                "monster": "Lampling",
                "monster_identifier": "lampling",
                "locations": [
                  {
                    "location": "Caverns of Conflagration",
                    "location_identifier": "caverns-of-conflagration",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Lower Echelon",
                    "location_identifier": "circle-of-temper-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Sepulchre of Flames",
                    "location_identifier": "sepulchre-of-flames",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 189,
                "monster": "Leafy Larrikin",
                "monster_identifier": "leafy-larrikin",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 190,
                "monster": "Leery Lout",
                "monster_identifier": "leery-lout",
                "locations": [
                  {
                    "location": "Circle of Conquest - Lower Echelon",
                    "location_identifier": "circle-of-conquest-lower-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Lower Echelon",
                    "location_identifier": "circle-of-indulgence-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Lower Echelon",
                    "location_identifier": "circle-of-temper-lower-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 191,
                "monster": "Lips",
                "monster_identifier": "lips",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Lower Echelon",
                    "location_identifier": "circle-of-conquest-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 338,
                "monster": "Liquid Metal Slime",
                "monster_identifier": "liquid-metal-slime",
                "locations": [
                  {
                    "location": "Barbatos's Bastion",
                    "location_identifier": "barbatoss-bastion",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Conqueror's Keep",
                    "location_identifier": "conquerors-keep",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Dragonspate",
                    "location_identifier": "dragonspate",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 453,
                "monster": "Living Statue",
                "monster_identifier": "living-statue",
                "locations": [
                  {
                    "location": "Aamon's Sanctum",
                    "location_identifier": "aamons-sanctum",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 192,
                "monster": "Lumbering Lizard",
                "monster_identifier": "lumbering-lizard",
                "locations": [
                  {
                    "location": "Circle of Conquest - Lower Echelon",
                    "location_identifier": "circle-of-conquest-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": true
                  }
                ]
              },
              {
                "monster_id": 283,
                "monster": "Lump Shaman",
                "monster_identifier": "lump-shaman",
                "locations": [
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 194,
                "monster": "Lunatick",
                "monster_identifier": "lunatick",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Lower Echelon",
                    "location_identifier": "circle-of-conquest-lower-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Lower Echelon",
                    "location_identifier": "circle-of-temper-lower-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 195,
                "monster": "Mad Mollusk",
                "monster_identifier": "mad-mollusk",
                "locations": [
                  {
                    "location": "Circle of Conquest - Lower Echelon",
                    "location_identifier": "circle-of-conquest-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 299,
                "monster": "Mandrake Major",
                "monster_identifier": "mandrake-major",
                "locations": [
                  {
                    "location": "Barbatos's Bastion",
                    "location_identifier": "barbatoss-bastion",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Fort Nox",
                    "location_identifier": "fort-nox",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "House of Shifting Sands",
                    "location_identifier": "house-of-shifting-sands",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 391,
                "monster": "Mangleclaw",
                "monster_identifier": "mangleclaw",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 425,
                "monster": "Maniacal Mole",
                "monster_identifier": "maniacal-mole",
                "locations": [
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 196,
                "monster": "Mecha-Mynah",
                "monster_identifier": "mecha-mynah",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Lower Echelon",
                    "location_identifier": "circle-of-fortitude-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 360,
                "monster": "Metal Dragon",
                "monster_identifier": "metal-dragon",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 348,
                "monster": "Metal King Slime",
                "monster_identifier": "metal-king-slime",
                "locations": [
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 323,
                "monster": "Metal Slime",
                "monster_identifier": "metal-slime",
                "locations": [
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Conqueror's Keep",
                    "location_identifier": "conquerors-keep",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation",
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Fort Nox",
                    "location_identifier": "fort-nox",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Grimglow Cave",
                    "location_identifier": "grimglow-cave",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation",
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Sepulchre of Flames",
                    "location_identifier": "sepulchre-of-flames",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation",
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 302,
                "monster": "Mimic",
                "monster_identifier": "mimic",
                "locations": [
                  {
                    "location": "The Whispwoods",
                    "location_identifier": "the-whispwoods",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 199,
                "monster": "Mischievous Mole",
                "monster_identifier": "mischievous-mole",
                "locations": [
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Lower Echelon",
                    "location_identifier": "circle-of-temper-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Terrestria",
                    "location_identifier": "terrestria",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 553,
                "monster": "Missing Lynx",
                "monster_identifier": "missing-lynx",
                "locations": [
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": true
                  }
                ]
              },
              {
                "monster_id": 551,
                "monster": "Mogus",
                "monster_identifier": "mogus",
                "locations": [
                  {
                    "location": "Conqueror's Keep",
                    "location_identifier": "conquerors-keep",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 201,
                "monster": "Monolog",
                "monster_identifier": "monolog",
                "locations": [
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 284,
                "monster": "Morphean Mushroom",
                "monster_identifier": "morphean-mushroom",
                "locations": [
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Grimglow Cave",
                    "location_identifier": "grimglow-cave",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 203,
                "monster": "Mouseflap",
                "monster_identifier": "mouseflap",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Lower Echelon",
                    "location_identifier": "circle-of-indulgence-lower-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Hotcake Heap",
                    "location_identifier": "hotcake-heap",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 207,
                "monster": "Mummy Boy",
                "monster_identifier": "mummy-boy",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "House of Shifting Sands",
                    "location_identifier": "house-of-shifting-sands",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 510,
                "monster": "Night Sneaker",
                "monster_identifier": "night-sneaker",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 366,
                "monster": "Noble Gasbagon",
                "monster_identifier": "noble-gasbagon",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 211,
                "monster": "Odd Cob",
                "monster_identifier": "odd-cob",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Hotcake Heap",
                    "location_identifier": "hotcake-heap",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 424,
                "monster": "Orc King",
                "monster_identifier": "orc-king",
                "locations": [
                  {
                    "location": "Barbatos's Bastion",
                    "location_identifier": "barbatoss-bastion",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 604,
                "monster": "Overtoad",
                "monster_identifier": "overtoad",
                "locations": [
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 333,
                "monster": "Pasty Pastry",
                "monster_identifier": "pasty-pastry",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 287,
                "monster": "Peeper",
                "monster_identifier": "peeper",
                "locations": [
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 315,
                "monster": "Phantom Fencer",
                "monster_identifier": "phantom-fencer",
                "locations": [
                  {
                    "location": "Cradle of Corruption - Lower Level",
                    "location_identifier": "circle-of-corruption-lower-level",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Cradle of Corruption - Middle Level",
                    "location_identifier": "circle-of-corruption-middle-level",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Cradle of Corruption - Upper Level",
                    "location_identifier": "circle-of-corruption-upper-level",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 219,
                "monster": "Pocus Poppet",
                "monster_identifier": "pocus-poppet",
                "locations": [
                  {
                    "location": "Cradle of Corruption - Lower Level",
                    "location_identifier": "circle-of-corruption-lower-level",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Cradle of Corruption - Middle Level",
                    "location_identifier": "circle-of-corruption-middle-level",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Cradle of Corruption - Upper Level",
                    "location_identifier": "circle-of-corruption-upper-level",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 220,
                "monster": "Pogoin' Penguin",
                "monster_identifier": "pogoin-penguin",
                "locations": [
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 305,
                "monster": "Puffpoise",
                "monster_identifier": "puffpoise",
                "locations": [
                  {
                    "location": "Aamon's Sanctum",
                    "location_identifier": "aamons-sanctum",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 223,
                "monster": "Putrefido",
                "monster_identifier": "putrefido",
                "locations": [
                  {
                    "location": "Circle of Conquest - Lower Echelon",
                    "location_identifier": "circle-of-conquest-lower-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Lower Echelon",
                    "location_identifier": "circle-of-indulgence-lower-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 226,
                "monster": "Restless Armour",
                "monster_identifier": "restless-armour",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Lower Echelon",
                    "location_identifier": "circle-of-fortitude-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Fort Nox",
                    "location_identifier": "fort-nox",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "The Watchtower",
                    "location_identifier": "the-watchtower",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 309,
                "monster": "Rockbomb",
                "monster_identifier": "rockbomb",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Sepulchre of Flames",
                    "location_identifier": "sepulchre-of-flames",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 402,
                "monster": "Roistering Rooster",
                "monster_identifier": "roistering-rooster",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": true
                  }
                ]
              },
              {
                "monster_id": 438,
                "monster": "Ronin Raccoon",
                "monster_identifier": "ronin-raccoon",
                "locations": [
                  {
                    "location": "The Whispwoods",
                    "location_identifier": "the-whispwoods",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 228,
                "monster": "Rubble Slime",
                "monster_identifier": "rubble-slime",
                "locations": [
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 448,
                "monster": "Saccharine Sacksquatch",
                "monster_identifier": "saccharine-sacksquatch",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 229,
                "monster": "Sacksquatch",
                "monster_identifier": "sacksquatch",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Lower Echelon",
                    "location_identifier": "circle-of-fortitude-lower-echelon",
                    "seasons": [
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 230,
                "monster": "Scallop Slime",
                "monster_identifier": "scallop-slime",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Gleaming Grotto",
                    "location_identifier": "gleaming-grotto",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation",
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 475,
                "monster": "Sculptrice",
                "monster_identifier": "sculptrice",
                "locations": [
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Grimglow Cave",
                    "location_identifier": "grimglow-cave",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 327,
                "monster": "Scuttle Slime",
                "monster_identifier": "scuttle-slime",
                "locations": [
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 271,
                "monster": "See Urchin",
                "monster_identifier": "see-urchin",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 518,
                "monster": "Sekerleton",
                "monster_identifier": "sekerleton",
                "locations": [
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 234,
                "monster": "Shadow",
                "monster_identifier": "shadow",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Lower Echelon",
                    "location_identifier": "circle-of-fortitude-lower-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Lower Echelon",
                    "location_identifier": "circle-of-temper-lower-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Dragonspate",
                    "location_identifier": "dragonspate",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Sepulchre of Flames",
                    "location_identifier": "sepulchre-of-flames",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 235,
                "monster": "Sham Hatwitch",
                "monster_identifier": "sham-hatwitch",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 105,
                "monster": "She-Slime",
                "monster_identifier": "she-slime",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Lower Echelon",
                    "location_identifier": "circle-of-indulgence-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Lower Echelon",
                    "location_identifier": "circle-of-temper-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 447,
                "monster": "Shivery Shrubbery",
                "monster_identifier": "shivery-shrubbery",
                "locations": [
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Desserted Dungeon",
                    "location_identifier": "desserted-dungeon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 481,
                "monster": "Sintaur",
                "monster_identifier": "sintaur",
                "locations": [
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 415,
                "monster": "Skelegon",
                "monster_identifier": "skelegon",
                "locations": [
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 238,
                "monster": "Skeleton",
                "monster_identifier": "skeleton",
                "locations": [
                  {
                    "location": "Circle of Conquest - Lower Echelon",
                    "location_identifier": "circle-of-conquest-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation",
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 508,
                "monster": "Skeleton Swordsman",
                "monster_identifier": "skeleton-swordsman",
                "locations": [
                  {
                    "location": "Aamon's Sanctum",
                    "location_identifier": "aamons-sanctum",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Dragonspate",
                    "location_identifier": "dragonspate",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 520,
                "monster": "Skellyfish",
                "monster_identifier": "skellyfish",
                "locations": [
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 273,
                "monster": "Skipper",
                "monster_identifier": "skipper",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Lower Echelon",
                    "location_identifier": "circle-of-fortitude-lower-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 101,
                "monster": "Slime",
                "monster_identifier": "slime",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Terrestria",
                    "location_identifier": "terrestria",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 241,
                "monster": "Slime Knight",
                "monster_identifier": "slime-knight",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Lower Echelon",
                    "location_identifier": "circle-of-fortitude-lower-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 243,
                "monster": "Slime Stack",
                "monster_identifier": "slime-stack",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Lower Echelon",
                    "location_identifier": "circle-of-fortitude-lower-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 245,
                "monster": "Snail Slime",
                "monster_identifier": "snail-slime",
                "locations": [
                  {
                    "location": "Circle of Caprice - Lower Echelon",
                    "location_identifier": "circle-of-caprice-lower-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 408,
                "monster": "Snowbird",
                "monster_identifier": "snowbird",
                "locations": [
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 246,
                "monster": "Snowmangler",
                "monster_identifier": "snowmangler",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Lower Echelon",
                    "location_identifier": "circle-of-indulgence-lower-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 247,
                "monster": "Soft Serve Spook",
                "monster_identifier": "soft-serve-spook",
                "locations": [
                  {
                    "location": "Circle of Indulgence - Lower Echelon",
                    "location_identifier": "circle-of-indulgence-lower-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 507,
                "monster": "Soulspawn",
                "monster_identifier": "soulspawn",
                "locations": [
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 386,
                "monster": "Spinchilla",
                "monster_identifier": "spinchilla",
                "locations": [
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 248,
                "monster": "Spiny Slime",
                "monster_identifier": "spiny-slime",
                "locations": [
                  {
                    "location": "Circle of Fortitude - Middle Echelon",
                    "location_identifier": "circle-of-fortitude-middle-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 292,
                "monster": "Splatypunk",
                "monster_identifier": "splatypunk",
                "locations": [
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "House of Shifting Sands",
                    "location_identifier": "house-of-shifting-sands",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 252,
                "monster": "Stark Raven",
                "monster_identifier": "stark-raven",
                "locations": [
                  {
                    "location": "Circle of Temper - Lower Echelon",
                    "location_identifier": "circle-of-temper-lower-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation",
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 446,
                "monster": "Stone Golem",
                "monster_identifier": "stone-golem",
                "locations": [
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "House of Shifting Sands",
                    "location_identifier": "house-of-shifting-sands",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 493,
                "monster": "Stout Troll",
                "monster_identifier": "stout-troll",
                "locations": [
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": true
                  }
                ]
              },
              {
                "monster_id": 254,
                "monster": "Stump Chump",
                "monster_identifier": "stump-chump",
                "locations": [
                  {
                    "location": "Terrestria",
                    "location_identifier": "terrestria",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 256,
                "monster": "Succubat",
                "monster_identifier": "succubat",
                "locations": [
                  {
                    "location": "Cradle of Corruption - Lower Level",
                    "location_identifier": "circle-of-corruption-lower-level",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Cradle of Corruption - Upper Level",
                    "location_identifier": "circle-of-corruption-upper-level",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 469,
                "monster": "Sugar Baddie",
                "monster_identifier": "sugar-baddie",
                "locations": [
                  {
                    "location": "Battenburg",
                    "location_identifier": "battenburg",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Middle Echelon",
                    "location_identifier": "circle-of-indulgence-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 304,
                "monster": "Sugarstar Slime",
                "monster_identifier": "sugarstar-slime",
                "locations": [
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 418,
                "monster": "Sweaty Yeti",
                "monster_identifier": "sweaty-yeti",
                "locations": [
                  {
                    "location": "Circle of Caprice - Middle Echelon",
                    "location_identifier": "circle-of-caprice-middle-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 435,
                "monster": "Tantamount",
                "monster_identifier": "tantamount",
                "locations": [
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Spring"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 259,
                "monster": "Teeny Sanguini",
                "monster_identifier": "teeny-sanguini",
                "locations": [
                  {
                    "location": "Terrestria",
                    "location_identifier": "terrestria",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Precipitation",
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 260,
                "monster": "Toady",
                "monster_identifier": "toady",
                "locations": [
                  {
                    "location": "Circle of Temper - Lower Echelon",
                    "location_identifier": "circle-of-temper-lower-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 485,
                "monster": "Togre",
                "monster_identifier": "togre",
                "locations": [
                  {
                    "location": "Barbatos's Bastion",
                    "location_identifier": "barbatoss-bastion",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Cradle of Corruption - Middle Level",
                    "location_identifier": "circle-of-corruption-middle-level",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Cradle of Corruption - Upper Level",
                    "location_identifier": "circle-of-corruption-upper-level",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 397,
                "monster": "Tufty Tot",
                "monster_identifier": "tufty-tot",
                "locations": [
                  {
                    "location": "Circle of Caprice - Upper Echelon",
                    "location_identifier": "circle-of-caprice-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Fortitude - Upper Echelon",
                    "location_identifier": "circle-of-fortitude-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Indulgence - Upper Echelon",
                    "location_identifier": "circle-of-indulgence-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 320,
                "monster": "Ursa Major",
                "monster_identifier": "ursa-major",
                "locations": [
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Grimglow Cave",
                    "location_identifier": "grimglow-cave",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 262,
                "monster": "Vampire Cat",
                "monster_identifier": "vampire-cat",
                "locations": [
                  {
                    "location": "Caverns of Conflagration",
                    "location_identifier": "caverns-of-conflagration",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Temper - Middle Echelon",
                    "location_identifier": "circle-of-temper-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Sepulchre of Flames",
                    "location_identifier": "sepulchre-of-flames",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 263,
                "monster": "Vegandragora",
                "monster_identifier": "vegandragora",
                "locations": [
                  {
                    "location": "Terrestria",
                    "location_identifier": "terrestria",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 102,
                "monster": "Wing Slime",
                "monster_identifier": "wing-slime",
                "locations": [
                  {
                    "location": "Circle of Conquest - Lower Echelon",
                    "location_identifier": "circle-of-conquest-lower-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Terrestria",
                    "location_identifier": "terrestria",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall"
                    ],
                    "weathers": [
                      "Precipitation",
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 270,
                "monster": "Woebergine",
                "monster_identifier": "woebergine",
                "locations": [
                  {
                    "location": "Circle of Conquest - Lower Echelon",
                    "location_identifier": "circle-of-conquest-lower-echelon",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Terrestria",
                    "location_identifier": "terrestria",
                    "seasons": [
                      "Fall"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 362,
                "monster": "Wyrtoise",
                "monster_identifier": "wyrtoise",
                "locations": [
                  {
                    "location": "Circle of Temper - Upper Echelon",
                    "location_identifier": "circle-of-temper-upper-echelon",
                    "seasons": [
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  }
                ]
              },
              {
                "monster_id": 389,
                "monster": "Zaptile",
                "monster_identifier": "zaptile",
                "locations": [
                  {
                    "location": "Circle of Conquest - Middle Echelon",
                    "location_identifier": "circle-of-conquest-middle-echelon",
                    "seasons": [
                      "Spring",
                      "Summer",
                      "Fall",
                      "Winter"
                    ],
                    "weathers": [
                      "Sun"
                    ],
                    "mini_boss": false
                  },
                  {
                    "location": "Circle of Conquest - Upper Echelon",
                    "location_identifier": "circle-of-conquest-upper-echelon",
                    "seasons": [
                      "Summer"
                    ],
                    "weathers": [
                      "Precipitation"
                    ],
                    "mini_boss": false
                  }
                ]
              }
            ]
            
            """;

        /// <summary>
        /// Every synthesis recipe in the entire game. There are 4 types of recipes:
        /// 1. 2 Monsters of certain breeds
        /// 2. 4 Monsters of certain breeds
        /// 3. 2 Monsters: one is of a certain breed, the other is of a certain family (and its rank could be anything).
        /// 4. 2 Monsters: one is of a certain family, the other is of a certain family, and one of them has a certain rank (rank of the other could be anything).
        /// </summary>
        public const string SynthesesJsonString = """
            [
              {
                "Result": "A3G15",
                "Parent1": "Killing Machine",
                "Parent2": "Bamboogieman"
              },
              {
                "Result": "Aamon",
                "Parent1": "Rabid Rector",
                "Parent2": "Drooling Ghoul"
              },
              {
                "Result": "Abominable Showman",
                "GrandParent1A": "Sweaty Yeti",
                "GrandParent1B": "Powie Yowie",
                "GrandParent2A": "Fightgeist",
                "GrandParent2B": "Frolicker"
              },
              {
                "Result": "Abracadabrador",
                "Parent1": "Foo Dog",
                "Parent2": "Lump Shaman"
              },
              {
                "Result": "Abracadabrador",
                "Parent1": "Material Family (D)",
                "Parent2": "Beast Family (D)"
              },
              {
                "Result": "Abyss Diver",
                "Parent1": "Dragon Family (D)",
                "Parent2": "Undead Family (D)"
              },
              {
                "Result": "Abyss Diver",
                "Parent1": "Wyrtle",
                "Parent2": "Skeleton Soldier"
              },
              {
                "Result": "Abyssal Dragon",
                "Parent1": "Wyrmhole Dragon",
                "Parent2": "Barbarus"
              },
              {
                "Result": "Admirer",
                "Parent1": "Blue Moon",
                "Parent2": "Mudraker"
              },
              {
                "Result": "Admirer",
                "Parent1": "Material Family (B)",
                "Parent2": "Undead Family (B)"
              },
              {
                "Result": "Airbagon",
                "Parent1": "Toady",
                "Parent2": "Killer Gila"
              },
              {
                "Result": "Alarmour",
                "Parent1": "Harmour",
                "Parent2": "Grim Keeper"
              },
              {
                "Result": "Alarmour",
                "Parent1": "Material Family (B)",
                "Parent2": "Demon Family (B)"
              },
              {
                "Result": "Angel Slime",
                "Parent1": "Mitey Oak",
                "Parent2": "Healslime"
              },
              {
                "Result": "Angel Slime",
                "Parent1": "Slime Family (E)",
                "Parent2": "Nature Family (E)"
              },
              {
                "Result": "Antguzzler",
                "Parent1": "Airbagon",
                "Parent2": "Fat Rat"
              },
              {
                "Result": "Archdemon",
                "Parent1": "Demon Family (B)",
                "Parent2": "Dragon Family (B)"
              },
              {
                "Result": "Archdemon",
                "Parent1": "Grim Keeper",
                "Parent2": "Dessert Demon"
              },
              {
                "Result": "Armoured Scorpion",
                "Parent1": "Nature Family (C)",
                "Parent2": "Material Family (C)"
              },
              {
                "Result": "Armoured Scorpion",
                "Parent1": "Scornet",
                "Parent2": "Killing Machine"
              },
              {
                "Result": "Armoured Wartoise",
                "Parent1": "Bongo Drongo",
                "Parent2": "Dragonthorn"
              },
              {
                "Result": "Armoured Wartoise",
                "Parent1": "Dragon Family (F)",
                "Parent2": "Material Family (F)"
              },
              {
                "Result": "Atlas",
                "Parent1": "Gigantes",
                "Parent2": "Stout Troll"
              },
              {
                "Result": "Avarith",
                "Parent1": "Chihuawyrm",
                "Parent2": "Hooper Trooper"
              },
              {
                "Result": "Avian Android",
                "Parent1": "Mecha-Mynah",
                "Parent2": "Damselfly"
              },
              {
                "Result": "Avian Android",
                "Parent1": "Nature Family (Any)",
                "Parent2": "Mecha-Mynah"
              },
              {
                "Result": "Avian Android",
                "Parent1": "Nature Family (F)",
                "Parent2": "Material Family (F)"
              },
              {
                "Result": "Awebergine",
                "Parent1": "Pogoin' Penguin",
                "Parent2": "Woebergine"
              },
              {
                "Result": "Axesaurus",
                "Parent1": "Dragon Family (D)",
                "Parent2": "Demon Family (D)"
              },
              {
                "Result": "Axesaurus",
                "Parent1": "Gasbagon",
                "Parent2": "Hood"
              },
              {
                "Result": "Axesaurus",
                "Parent1": "Mandrake Major",
                "Parent2": "Material Family (Any)"
              },
              {
                "Result": "Axesaurus",
                "Parent1": "Mandrake Major",
                "Parent2": "Dragon Family (Any)"
              },
              {
                "Result": "Bag o' Laughs",
                "Parent1": "Slime Family (G)",
                "Parent2": "Material Family (G)"
              },
              {
                "Result": "Bag o' Sweets",
                "Parent1": "Bag o' Tricks",
                "Parent2": "Sugar Baddie"
              },
              {
                "Result": "Bag o' Tricks",
                "Parent1": "Goodybag",
                "Parent2": "Sugarstar Slime"
              },
              {
                "Result": "Bagworm",
                "Parent1": "Beast Family (F)",
                "Parent2": "Nature Family (F)"
              },
              {
                "Result": "Bagworm",
                "Parent1": "Stump Chump",
                "Parent2": "Eggsoskeleton"
              },
              {
                "Result": "Baleen Mage",
                "Parent1": "Overtoad",
                "Parent2": "Mogus"
              },
              {
                "Result": "Balhib",
                "GrandParent1A": "Magmalice",
                "GrandParent1B": "Firn Fiend",
                "GrandParent2A": "Coralossus",
                "GrandParent2B": "Stone Golem"
              },
              {
                "Result": "Balzack",
                "Parent1": "Night Clubber",
                "Parent2": "Abominable Showman"
              },
              {
                "Result": "Bamboogieman",
                "Parent1": "Hard-Boiled Eggsoskeleton",
                "Parent2": "Bambooligan"
              },
              {
                "Result": "Bambooligan",
                "Parent1": "String Fella",
                "Parent2": "Eggsoskeleton"
              },
              {
                "Result": "Bantamweight",
                "Parent1": "Stark Raven",
                "Parent2": "Bludgerigar"
              },
              {
                "Result": "Baramos",
                "Parent1": "Umbra",
                "Parent2": "Boss Troll"
              },
              {
                "Result": "Barbarus",
                "Parent1": "Equinox",
                "Parent2": "Greygnarl"
              },
              {
                "Result": "Barbatos",
                "Parent1": "Moosifer",
                "Parent2": "Marquis De Leon"
              },
              {
                "Result": "Beanie Meanie",
                "Parent1": "Cruelcumber",
                "Parent2": "Odd Cob"
              },
              {
                "Result": "Behemoth Slime",
                "Parent1": "Slime",
                "Parent2": "Jargon"
              },
              {
                "Result": "Behemoth Slime",
                "Parent1": "Slime Family (E)",
                "Parent2": "Dragon Family (E)"
              },
              {
                "Result": "Beleth",
                "Parent1": "Demon Family (E)",
                "Parent2": "Dragon Family (E)"
              },
              {
                "Result": "Beleth",
                "Parent1": "Erazor Blade",
                "Parent2": "Dancing Devil"
              },
              {
                "Result": "Belial",
                "Parent1": "Archdemon",
                "Parent2": "Buffalogre"
              },
              {
                "Result": "Belisha Beakon",
                "Parent1": "Nature Family (B)",
                "Parent2": "Undead Family (B)"
              },
              {
                "Result": "Belisha Beakon",
                "Parent1": "Weaken Beakon",
                "Parent2": "Crabber Dabber Doo"
              },
              {
                "Result": "Beshemoth Slime",
                "Parent1": "Behemoth Slime",
                "Parent2": "She-Slime"
              },
              {
                "Result": "Bilhaw",
                "Parent1": "Demon Family (B)",
                "Parent2": "Material Family (B)"
              },
              {
                "Result": "Bilhaw",
                "Parent1": "Sintaur",
                "Parent2": "Moosifer"
              },
              {
                "Result": "Bishop Ladja",
                "Parent1": "Hyperanemon",
                "Parent2": "Aamon"
              },
              {
                "Result": "Black Dragon",
                "Parent1": "Dragon Family (B)",
                "Parent2": "Demon Family (B)"
              },
              {
                "Result": "Black Dragon",
                "Parent1": "Great Argon Lizard",
                "Parent2": "Grim Keeper"
              },
              {
                "Result": "Blinkster",
                "Parent1": "Winky",
                "Parent2": "Ghost"
              },
              {
                "Result": "Blizzybody",
                "Parent1": "Frostburn",
                "Parent2": "Beleth"
              },
              {
                "Result": "Bloodbonnet",
                "Parent1": "Peeper",
                "Parent2": "Dancing Flame"
              },
              {
                "Result": "Bloody Hand",
                "Parent1": "Muddy Hand",
                "Parent2": "Dead Resident"
              },
              {
                "Result": "Bloody Hand",
                "Parent1": "Undead Family (D)",
                "Parent2": "Material Family (D)"
              },
              {
                "Result": "Bludgerigar",
                "Parent1": "Beast Family (G)",
                "Parent2": "Nature Family (G)"
              },
              {
                "Result": "Blue Moon",
                "Parent1": "Material Family (C)",
                "Parent2": "Undead Family (C)"
              },
              {
                "Result": "Bobonga",
                "Parent1": "Dragon Family (C)",
                "Parent2": "Beast Family (C)"
              },
              {
                "Result": "Bobonga",
                "Parent1": "Jargon",
                "Parent2": "Low Djinks"
              },
              {
                "Result": "Bodkin Archer",
                "Parent1": "Cruelcumber",
                "Parent2": "Picksy"
              },
              {
                "Result": "Bodkin Fletcher",
                "Parent1": "Bodkin Archer",
                "Parent2": "Walking Corpse"
              },
              {
                "Result": "Bodkin Fletcher",
                "Parent1": "Demon Family (E)",
                "Parent2": "Beast Family (E)"
              },
              {
                "Result": "Bomboulder",
                "Parent1": "Material Family (C)",
                "Parent2": "Slime Family (C)"
              },
              {
                "Result": "Bomboulder",
                "Parent1": "Rockbomb",
                "Parent2": "Cureslime"
              },
              {
                "Result": "Bone Baron",
                "Parent1": "Sekerleton",
                "Parent2": "Grim Rider"
              },
              {
                "Result": "Bone Baron",
                "Parent1": "Undead Family (B)",
                "Parent2": "Beast Family (B)"
              },
              {
                "Result": "Bone Idol",
                "Parent1": "Dead Resident",
                "Parent2": "Vampire Cat"
              },
              {
                "Result": "Bone Idol",
                "Parent1": "Undead Family (D)",
                "Parent2": "Dragon Family (D)"
              },
              {
                "Result": "Bones of Baramos",
                "Parent1": "Baramos",
                "Parent2": "Skelegon"
              },
              {
                "Result": "Bongo Drongo",
                "Parent1": "Dragon Family (F)",
                "Parent2": "Material Family (F)"
              },
              {
                "Result": "Bongo Fandango",
                "Parent1": "Frostburn",
                "Parent2": "Bongo Drongo"
              },
              {
                "Result": "Bongo Fandango",
                "Parent1": "Material Family (C)",
                "Parent2": "Dragon Family (C)"
              },
              {
                "Result": "Boppin' Badger",
                "Parent1": "Beast Family (F)",
                "Parent2": "Slime Family (F)"
              },
              {
                "Result": "Boppin' Badger",
                "Parent1": "Mischievous Mole",
                "Parent2": "Vegandragora"
              },
              {
                "Result": "Boreal Serpent",
                "Parent1": "Ethereal Serpent",
                "Parent2": "Tundragster"
              },
              {
                "Result": "Boss Troll",
                "Parent1": "Cyclops",
                "Parent2": "Tuskateer"
              },
              {
                "Result": "Boss Troll",
                "Parent1": "Cyclops",
                "Parent2": "Mimic with Cheese"
              },
              {
                "Result": "Box Slime",
                "Parent1": "She-Slime",
                "Parent2": "Material Family (Any)"
              },
              {
                "Result": "Box Slime",
                "Parent1": "She-Slime",
                "Parent2": "Bubble Slime"
              },
              {
                "Result": "Brimstone Bulb",
                "Parent1": "Nature Family (D)",
                "Parent2": "Slime Family (D)"
              },
              {
                "Result": "Brimstone Bulb",
                "Parent1": "Ornery Onion",
                "Parent2": "Morphean Mushroom"
              },
              {
                "Result": "Briny Bronco",
                "Parent1": "Dragon Family (F)",
                "Parent2": "Nature Family (F)"
              },
              {
                "Result": "Briny Bronco",
                "Parent1": "Toady",
                "Parent2": "Small Fry"
              },
              {
                "Result": "Brollygagger",
                "Parent1": "Material Family (E)",
                "Parent2": "Undead Family (E)"
              },
              {
                "Result": "Brownie",
                "Parent1": "Beast Family (E)",
                "Parent2": "Material Family (E)"
              },
              {
                "Result": "Brownie",
                "Parent1": "Hammerhood",
                "Parent2": "Splatypunk"
              },
              {
                "Result": "Bubble Slime",
                "Parent1": "Slimeshroom",
                "Parent2": "Killer Gila"
              },
              {
                "Result": "Buddy Slime",
                "Parent1": "Slime Family (G)",
                "Parent2": "Nature Family (G)"
              },
              {
                "Result": "Buffalogre",
                "Parent1": "Hyperboarean",
                "Parent2": "Fowl Beast"
              },
              {
                "Result": "Bullfinch",
                "Parent1": "Bantamweight",
                "Parent2": "Beast Family (Any)"
              },
              {
                "Result": "Bullfinch",
                "Parent1": "Bantamweight",
                "Parent2": "Foo Dog"
              },
              {
                "Result": "Bunicorn",
                "Parent1": "Fat Rat",
                "Parent2": "Nardragon"
              },
              {
                "Result": "Buntzenberner",
                "GrandParent1A": "Dancing Flame",
                "GrandParent1B": "Frostburn",
                "GrandParent2A": "Soulspawn",
                "GrandParent2B": "Brimstone Bulb"
              },
              {
                "Result": "Cactiball",
                "Parent1": "Disfigurine",
                "Parent2": "Nature Family (Any)"
              },
              {
                "Result": "Calasmos",
                "Parent1": "The Darkling",
                "Parent2": "Nelgel the Netherfiend"
              },
              {
                "Result": "Calypso King",
                "Parent1": "Beast Family (D)",
                "Parent2": "Material Family (D)"
              },
              {
                "Result": "Candy Cat",
                "Parent1": "Fromage Fray",
                "Parent2": "Great Sabrecub"
              },
              {
                "Result": "Cannibox",
                "Parent1": "Bag o' Laughs",
                "Parent2": "Eggsoskeleton"
              },
              {
                "Result": "Cannonbrawler",
                "Parent1": "Bodkin Archer",
                "Parent2": "Mecha-Mynah"
              },
              {
                "Result": "Cannonbrawler",
                "Parent1": "Demon Family (F)",
                "Parent2": "Material Family (F)"
              },
              {
                "Result": "Capsichum",
                "Parent1": "Nature Family (G)",
                "Parent2": "Material Family (G)"
              },
              {
                "Result": "Carnivine",
                "Parent1": "Cannibox",
                "Parent2": "Treeface"
              },
              {
                "Result": "Carnivine",
                "Parent1": "Nature Family (D)",
                "Parent2": "Undead Family (D)"
              },
              {
                "Result": "Cauldragon",
                "Parent1": "Dragon Family (E)",
                "Parent2": "Undead Family (E)"
              },
              {
                "Result": "Cauldragon",
                "Parent1": "Jargon",
                "Parent2": "Killer Gila"
              },
              {
                "Result": "Cetacean Sorcerer",
                "Parent1": "Baleen Mage",
                "Parent2": "King Slick Slime"
              },
              {
                "Result": "Cheater Cheetah",
                "Parent1": "Beast Family (D)",
                "Parent2": "Slime Family (D)"
              },
              {
                "Result": "Cheater Cheetah",
                "Parent1": "Weartiger",
                "Parent2": "Ursa Major"
              },
              {
                "Result": "Chimaera",
                "Parent1": "Nature Family (E)",
                "Parent2": "Dragon Family (E)"
              },
              {
                "Result": "Chimaera",
                "Parent1": "Pogoin' Penguin",
                "Parent2": "Imp"
              },
              {
                "Result": "Chocolate Golem",
                "Parent1": "Goonache Goodie",
                "Parent2": "Mud Mannequin"
              },
              {
                "Result": "Chocolate Whisp",
                "Parent1": "Soft Serve Spook",
                "Parent2": "Chocolate Golem"
              },
              {
                "Result": "Chocolate Whisp",
                "Parent1": "Undead Family (E)",
                "Parent2": "Slime Family (E)"
              },
              {
                "Result": "Clawvus",
                "Parent1": "Crowgre",
                "Parent2": "Gangleclaw"
              },
              {
                "Result": "Clobster",
                "Parent1": "Palooka Prawn",
                "Parent2": "Armoured Scorpion"
              },
              {
                "Result": "Clockwork Cuckoo",
                "Parent1": "Material Family (E)",
                "Parent2": "Nature Family (E)"
              },
              {
                "Result": "Clockwork Cuckoo",
                "Parent1": "Mecha-Mynah",
                "Parent2": "Cyclown"
              },
              {
                "Result": "Cloud Surfer",
                "Parent1": "Dancing Devil",
                "Parent2": "Cumaulus"
              },
              {
                "Result": "Cococoa Blobelisk",
                "Parent1": "Slime Family (D)",
                "Parent2": "Material Family (D)"
              },
              {
                "Result": "Cococoa Blobelisk",
                "Parent1": "Slime Stack",
                "Parent2": "Chocolate Whisp"
              },
              {
                "Result": "Coralossus",
                "Parent1": "Material Family (D)",
                "Parent2": "Nature Family (D)"
              },
              {
                "Result": "Corpsickle",
                "Parent1": "Walking Corpse",
                "Parent2": "Cauldragon"
              },
              {
                "Result": "Corvus",
                "GrandParent1A": "Lieutenant Hootingham-Gore",
                "GrandParent1B": "Lieutenant Goreham-Hogg",
                "GrandParent2A": "Lieutenant Goresby-Purrvis",
                "GrandParent2B": "Barbarus"
              },
              {
                "Result": "Cosmic Chimaera",
                "Parent1": "Chimaera",
                "Parent2": "Drackyma"
              },
              {
                "Result": "Cosmic Chimaera",
                "Parent1": "Nature Family (B)",
                "Parent2": "Demon Family (B)"
              },
              {
                "Result": "Crabber Dabber Doo",
                "Parent1": "Crabid",
                "Parent2": "Carnivine"
              },
              {
                "Result": "Crabber Dabber Doo",
                "Parent1": "Nature Family (C)",
                "Parent2": "Undead Family (C)"
              },
              {
                "Result": "Crabid",
                "Parent1": "Nature Family (E)",
                "Parent2": "Material Family (E)"
              },
              {
                "Result": "Crème Caraslime",
                "Parent1": "King Slime",
                "Parent2": "Pasty Pastry"
              },
              {
                "Result": "Croc-a-Bugle-Doo",
                "Parent1": "Briny Bronco",
                "Parent2": "Bongo Drongo"
              },
              {
                "Result": "Cross Eye",
                "Parent1": "See Urchin",
                "Parent2": "Beast Family (Any)"
              },
              {
                "Result": "Crowgre",
                "Parent1": "Liege Lizard",
                "Parent2": "Hades Condor"
              },
              {
                "Result": "Cruelcumber",
                "Parent1": "Bambooligan",
                "Parent2": "Capsichum"
              },
              {
                "Result": "Cumaulus",
                "Parent1": "Nature Family (G)",
                "Parent2": "Material Family (G)"
              },
              {
                "Result": "Cureslime",
                "Parent1": "Healslime",
                "Parent2": "Angel Slime"
              },
              {
                "Result": "Cursed Crooner",
                "Parent1": "King Kelp",
                "Parent2": "Lump Shaman"
              },
              {
                "Result": "Cursed Crooner",
                "Parent1": "Undead Family (D)",
                "Parent2": "Nature Family (D)"
              },
              {
                "Result": "Cyber Slime",
                "Parent1": "Killing Machine",
                "Parent2": "Rubble Slime"
              },
              {
                "Result": "Cyber Slime",
                "Parent1": "Slime Family (C)",
                "Parent2": "Material Family (C)"
              },
              {
                "Result": "Cyclops",
                "Parent1": "Cross Eye",
                "Parent2": "Hammerhood"
              },
              {
                "Result": "Cyclown",
                "Parent1": "Nature Family (F)",
                "Parent2": "Demon Family (F)"
              },
              {
                "Result": "Damselfly",
                "Parent1": "Dragonthorn",
                "Parent2": "Picksy"
              },
              {
                "Result": "Dancing Devil",
                "Parent1": "Demon Family (F)",
                "Parent2": "Undead Family (F)"
              },
              {
                "Result": "Dancing Devil",
                "Parent1": "Gremlin",
                "Parent2": "Undead Family (Any)"
              },
              {
                "Result": "Dancing Devil",
                "Parent1": "Gremlin",
                "Parent2": "Pan Piper"
              },
              {
                "Result": "Dancing Flame",
                "Parent1": "Hell Niño",
                "Parent2": "Grinferno"
              },
              {
                "Result": "Dancing Flame",
                "Parent1": "Material Family (D)",
                "Parent2": "Dragon Family (D)"
              },
              {
                "Result": "Dangler Fish",
                "Parent1": "Barracuda",
                "Parent2": "Ratatattack"
              },
              {
                "Result": "Dark Hare",
                "Parent1": "Beast Family (C)",
                "Parent2": "Slime Family (C)"
              },
              {
                "Result": "Dark Hare",
                "Parent1": "Spiked Hare",
                "Parent2": "Hypothermion"
              },
              {
                "Result": "Dark King Slime",
                "Parent1": "Dark Slime",
                "Parent2": "Dark Slime"
              },
              {
                "Result": "Dark King Slime",
                "Parent1": "Slime Family (D)",
                "Parent2": "Demon Family (D)"
              },
              {
                "Result": "Dark Sabrecat",
                "GrandParent1A": "Great Sabercat",
                "GrandParent1B": "Great Sabercat",
                "GrandParent2A": "Dark Sabrecub",
                "GrandParent2B": "Dark Hare"
              },
              {
                "Result": "Dark Sabrecat",
                "Parent1": "Beast Family (B)",
                "Parent2": "Demon Family (B)"
              },
              {
                "Result": "Dark Sabrecub",
                "Parent1": "Beast Family (E)",
                "Parent2": "Slime Family (E)"
              },
              {
                "Result": "Dark Sabrecub",
                "Parent1": "Shadow",
                "Parent2": "Great Sabrecub"
              },
              {
                "Result": "Dark Slime",
                "Parent1": "Imp",
                "Parent2": "Slime Family (Any)"
              },
              {
                "Result": "Dark Slime",
                "Parent1": "Slime Family (E)",
                "Parent2": "Demon Family (E)"
              },
              {
                "Result": "Dark Slime",
                "Parent1": "Succubat",
                "Parent2": "Slime Family (Any)"
              },
              {
                "Result": "Dead Resident",
                "Parent1": "Mummy Boy",
                "Parent2": "Skullrider"
              },
              {
                "Result": "Demon-at-arms",
                "Parent1": "Marrow Escapee",
                "Parent2": "Fright Knight"
              },
              {
                "Result": "Demon-at-arms",
                "Parent1": "Undead Family (B)",
                "Parent2": "Demon Family (B)"
              },
              {
                "Result": "Dessert Demon",
                "Parent1": "Chocolate Golem",
                "Parent2": "Imp"
              },
              {
                "Result": "Dhoulmagus",
                "Parent1": "Bishop Ladja",
                "Parent2": "Jugular joker"
              },
              {
                "Result": "Diamond Slime",
                "Parent1": "Metal King Slime",
                "Parent2": "Goodybag"
              },
              {
                "Result": "Disfigurine",
                "Parent1": "String Fella",
                "Parent2": "Dragonthorn"
              },
              {
                "Result": "Dora-in-Grey",
                "Parent1": "Iron Maiden",
                "Parent2": "Buntzenberner"
              },
              {
                "Result": "Drackolyte",
                "Parent1": "Demon Family (E)",
                "Parent2": "Slime Family (E)"
              },
              {
                "Result": "Drackolyte",
                "Parent1": "Whizzard",
                "Parent2": "Dracky"
              },
              {
                "Result": "Dracky",
                "Parent1": "Bludgerigar",
                "Parent2": "Gremlin"
              },
              {
                "Result": "Drackyma",
                "Parent1": "Demon Family (C)",
                "Parent2": "Nature Family (C)"
              },
              {
                "Result": "Drackyma",
                "Parent1": "Drackolyte",
                "Parent2": "Fightgeist"
              },
              {
                "Result": "Drag Racer",
                "Parent1": "Demon Family (F)",
                "Parent2": "Dragon Family (F)"
              },
              {
                "Result": "Drag Racer",
                "Parent1": "Nardragon",
                "Parent2": "Komodo"
              },
              {
                "Result": "Dragon Rider",
                "Parent1": "Wyvern",
                "Parent2": "Slime Knight"
              },
              {
                "Result": "Dragon Slime",
                "Parent1": "Drake Slime",
                "Parent2": "Green Dragon"
              },
              {
                "Result": "Dragon Slime",
                "Parent1": "Slime Family (D)",
                "Parent2": "Dragon Family (D)"
              },
              {
                "Result": "Dragonthorn",
                "Parent1": "Dragon Family (G)",
                "Parent2": "Nature Family (G)"
              },
              {
                "Result": "Draguar",
                "Parent1": "Beast Family (B)",
                "Parent2": "Nature Family (B)"
              },
              {
                "Result": "Draguar",
                "Parent1": "Missing Lynx",
                "Parent2": "Abyss Diver"
              },
              {
                "Result": "Drake Slime",
                "Parent1": "Slime",
                "Parent2": "Dragon Family (Any)"
              },
              {
                "Result": "Drake Slime",
                "Parent1": "Slime Family (F)",
                "Parent2": "Dragon Family (F)"
              },
              {
                "Result": "Drake Slime",
                "Parent1": "Wing Slime",
                "Parent2": "Small Fry"
              },
              {
                "Result": "Drakulard",
                "Parent1": "Dragon Family (B)",
                "Parent2": "Slime Family (B)"
              },
              {
                "Result": "Drakulard",
                "Parent1": "Drakularge",
                "Parent2": "Jowler"
              },
              {
                "Result": "Drakularge",
                "Parent1": "Jargon",
                "Parent2": "Triple Splatty"
              },
              {
                "Result": "Drakularge",
                "Parent1": "Jargon",
                "Parent2": "Goodybag"
              },
              {
                "Result": "Dread Dragon",
                "Parent1": "Green Dragon",
                "Parent2": "Golem"
              },
              {
                "Result": "Dread Dragooner",
                "Parent1": "Dragon Family (B)",
                "Parent2": "Undead Family (B)"
              },
              {
                "Result": "Dread Dragooner",
                "Parent1": "Dragon Rider",
                "Parent2": "Fright Knight"
              },
              {
                "Result": "Drohl Drone",
                "Parent1": "Demon Family (G)",
                "Parent2": "Undead Family (G)"
              },
              {
                "Result": "Drooling Ghoul",
                "Parent1": "Frolicker",
                "Parent2": "Shadow Slime"
              },
              {
                "Result": "Drooling Ghoul",
                "Parent1": "Undead Family (B)",
                "Parent2": "Slime Family (B)"
              },
              {
                "Result": "Dullahan",
                "Parent1": "Killing Machine",
                "Parent2": "Ogre"
              },
              {
                "Result": "Dullahan",
                "Parent1": "Undead Family (C)",
                "Parent2": "Dragon Family (C)"
              },
              {
                "Result": "Eggsoskeleton",
                "Parent1": "Beast Family (G)",
                "Parent2": "Material Family (G)"
              },
              {
                "Result": "Emperor Slime",
                "Parent1": "Diamond Slime",
                "Parent2": "Slionheart"
              },
              {
                "Result": "Equinox",
                "Parent1": "Tantamount",
                "Parent2": "Black Dragon"
              },
              {
                "Result": "Erazor Blade",
                "Parent1": "Bambooligan",
                "Parent2": "Wax Murderer"
              },
              {
                "Result": "Escudogre",
                "Parent1": "Leery Lout",
                "Parent2": "Hunter Mech"
              },
              {
                "Result": "Escudogre",
                "Parent1": "Material Family (E)",
                "Parent2": "Beast Family (E)"
              },
              {
                "Result": "Estark",
                "GrandParent1A": "Psaro the Manslayer",
                "GrandParent1B": "Nimzo",
                "GrandParent2A": "Rhapthorne",
                "GrandParent2B": "Nelgel the Netherfiend"
              },
              {
                "Result": "Evil Sir Leopold",
                "Parent1": "Dark Sabrecat",
                "Parent2": "King Foo Dog"
              },
              {
                "Result": "Ewwnicorn",
                "Parent1": "Giruffian",
                "Parent2": "Angel Slime"
              },
              {
                "Result": "Face Invader",
                "Parent1": "Coralossus",
                "Parent2": "Skeleton Swordsman"
              },
              {
                "Result": "Face Invader",
                "Parent1": "Material Family (C)",
                "Parent2": "Beast Family (C)"
              },
              {
                "Result": "Fandangow",
                "Parent1": "Nature Family (C)",
                "Parent2": "Demon Family (C)"
              },
              {
                "Result": "Fandangow",
                "Parent1": "Rockin' Rockhopper",
                "Parent2": "Cactiball"
              },
              {
                "Result": "Fat Rat",
                "Parent1": "Beast Family (G)",
                "Parent2": "Undead Family (G)"
              },
              {
                "Result": "Feral Slime",
                "Parent1": "Slime Family (Any)",
                "Parent2": "Antguzzler"
              },
              {
                "Result": "Feral Slime",
                "Parent1": "Slime Family (F)",
                "Parent2": "Beast Family (F)"
              },
              {
                "Result": "Feralball",
                "Parent1": "Nature Family (G)",
                "Parent2": "Beast Family (G)"
              },
              {
                "Result": "Fightgeist",
                "Parent1": "Ghost",
                "Parent2": "Dark Slime"
              },
              {
                "Result": "Fightgeist",
                "Parent1": "Undead Family (D)",
                "Parent2": "Slime Family (D)"
              },
              {
                "Result": "Firebird",
                "Parent1": "Nature Family (B)",
                "Parent2": "Dragon Family (B)"
              },
              {
                "Result": "Firebird",
                "Parent1": "Tartarus Eagle",
                "Parent2": "Flamethrower"
              },
              {
                "Result": "Firespirit",
                "Parent1": "Dragon Family (G)",
                "Parent2": "Undead Family (G)"
              },
              {
                "Result": "Firn Fiend",
                "Parent1": "Frostburn",
                "Parent2": "Well Wisher"
              },
              {
                "Result": "Firn Fiend",
                "Parent1": "Rockbomb",
                "Parent2": "Undead Family (Any)"
              },
              {
                "Result": "Flamethrower",
                "Parent1": "Dancing Flame",
                "Parent2": "Beleth"
              },
              {
                "Result": "Flamethrower",
                "Parent1": "Material Family (C)",
                "Parent2": "Nature Family (C)"
              },
              {
                "Result": "Flapdragon",
                "Parent1": "Dragon Family (C)",
                "Parent2": "Undead Family (C)"
              },
              {
                "Result": "Flapdragon",
                "Parent1": "Flython",
                "Parent2": "Gryphon"
              },
              {
                "Result": "Fluffy",
                "Parent1": "Prism peacock",
                "Parent2": "Snipevine"
              },
              {
                "Result": "Fluffy",
                "Parent1": "Prism peacock",
                "Parent2": "Greater Platypink"
              },
              {
                "Result": "Flutter Slime",
                "Parent1": "Slime Family (C)",
                "Parent2": "Nature Family (C)"
              },
              {
                "Result": "Flutter Slime",
                "Parent1": "Wing Slime",
                "Parent2": "Saccharine Sacksquatch"
              },
              {
                "Result": "Flying Saucers",
                "Parent1": "Horriflying Saucers",
                "Parent2": "Soulspawn"
              },
              {
                "Result": "Flying Saucers",
                "Parent1": "Material Family (C)",
                "Parent2": "Demon Family (C)"
              },
              {
                "Result": "Flython",
                "Parent1": "Dragon Family (F)",
                "Parent2": "Undead Family (F)"
              },
              {
                "Result": "Flython",
                "Parent1": "Gremlin",
                "Parent2": "Killer Gila"
              },
              {
                "Result": "Foebergine",
                "Parent1": "Awebergine",
                "Parent2": "Scourgette"
              },
              {
                "Result": "Foo Dog",
                "Parent1": "Beast Family (F)",
                "Parent2": "Material Family (F)"
              },
              {
                "Result": "Fowl Beast",
                "Parent1": "Bullfinch",
                "Parent2": "Moosifer"
              },
              {
                "Result": "Fowl Beast",
                "Parent1": "Nature Family (B)",
                "Parent2": "Beast Family (B)"
              },
              {
                "Result": "Freezing Fog",
                "Parent1": "Cumaulus",
                "Parent2": "Snowmangler"
              },
              {
                "Result": "Fright Bulb",
                "Parent1": "Slime Family (G)",
                "Parent2": "Demon Family (G)"
              },
              {
                "Result": "Fright Knight",
                "Parent1": "Skeleton Swordsman",
                "Parent2": "Roseguardin"
              },
              {
                "Result": "Frolicker",
                "Parent1": "Undead Family (E)",
                "Parent2": "Beast Family (E)"
              },
              {
                "Result": "Fromage Fey",
                "Parent1": "Fromage Fray",
                "Parent2": "Mouldy Slime"
              },
              {
                "Result": "Fromage Fray",
                "Parent1": "Sacksquatch",
                "Parent2": "Ghost"
              },
              {
                "Result": "Frostburn",
                "Parent1": "Freezing Fog",
                "Parent2": "Grinferno"
              },
              {
                "Result": "Frostburn",
                "Parent1": "Material Family (D)",
                "Parent2": "Undead Family (D)"
              },
              {
                "Result": "Funghoul",
                "Parent1": "Stump Chump",
                "Parent2": "Slimeshroom"
              },
              {
                "Result": "Gander",
                "Parent1": "Demon Family (C)",
                "Parent2": "Slime Family (C)"
              },
              {
                "Result": "Gander",
                "Parent1": "Peeper",
                "Parent2": "Zaptile"
              },
              {
                "Result": "Gangleclaw",
                "Parent1": "Mangleclaw",
                "Parent2": "Bomboulder"
              },
              {
                "Result": "Gangleclaw",
                "Parent1": "Nature Family (B)",
                "Parent2": "Material Family (B)"
              },
              {
                "Result": "Gargoyle",
                "Parent1": "Beast Family (D)",
                "Parent2": "Demon Family (D)"
              },
              {
                "Result": "Gargoyle",
                "Parent1": "Hawk Man",
                "Parent2": "Chimaera"
              },
              {
                "Result": "Garuda",
                "Parent1": "Pteranodon",
                "Parent2": "Bullfinch"
              },
              {
                "Result": "Gasbagon",
                "Parent1": "Airbagon",
                "Parent2": "Hell Niño"
              },
              {
                "Result": "Gem slime",
                "Parent1": "Metal King Slime",
                "Parent2": "Balhib"
              },
              {
                "Result": "Ghost",
                "Parent1": "Soft Serve Spook",
                "Parent2": "Sham Hatwitch"
              },
              {
                "Result": "Gigantes",
                "Parent1": "Cyclops",
                "Parent2": "Heligator"
              },
              {
                "Result": "Gigantes",
                "Parent1": "Demon Family (B)",
                "Parent2": "Nature Family (B)"
              },
              {
                "Result": "Giruffian",
                "Parent1": "Beast Family (D)",
                "Parent2": "Nature Family (D)"
              },
              {
                "Result": "Gnumesis",
                "Parent1": "Beast Family (C)",
                "Parent2": "Undead Family (C)"
              },
              {
                "Result": "Gnuriel",
                "Parent1": "Gnumesis",
                "Parent2": "Grotwyrm"
              },
              {
                "Result": "Golem",
                "Parent1": "Snowgre",
                "Parent2": "Stone Golem"
              },
              {
                "Result": "Goobonce",
                "Parent1": "Winky",
                "Parent2": "Frostburn"
              },
              {
                "Result": "Goodybag",
                "Parent1": "Material Family (E)",
                "Parent2": "Slime Family (E)"
              },
              {
                "Result": "Goodybag",
                "Parent1": "Pogoin' Penguin",
                "Parent2": "Bag o' Laughs"
              },
              {
                "Result": "Goomulonimbus",
                "Parent1": "Slime Family (B)",
                "Parent2": "Dragon Family (B)"
              },
              {
                "Result": "Goonache Goodie",
                "Parent1": "Fromage Fray",
                "Parent2": "Shell Slime"
              },
              {
                "Result": "Grandpa Slime",
                "Parent1": "Emperor Slime",
                "Parent2": "Gem slime"
              },
              {
                "Result": "Graven Idol",
                "Parent1": "Pocus Poppet",
                "Parent2": "Grincinerator"
              },
              {
                "Result": "Great Argon Lizard",
                "Parent1": "Drakularge",
                "Parent2": "Axesaurus"
              },
              {
                "Result": "Great Dragon",
                "Parent1": "Great Argon Lizard",
                "Parent2": "Sintaur"
              },
              {
                "Result": "Great Keeper",
                "Parent1": "Living Statue",
                "Parent2": "Serpent of the Scales"
              },
              {
                "Result": "Great Sabercat",
                "Parent1": "Beast Family (D)",
                "Parent2": "Dragon Family (D)"
              },
              {
                "Result": "Great Sabercat",
                "Parent1": "Great Sabrecub",
                "Parent2": "Green Dragon"
              },
              {
                "Result": "Great Sabrecub",
                "Parent1": "Slime Family (G)",
                "Parent2": "Beast Family (G)"
              },
              {
                "Result": "Greater Platypink",
                "GrandParent1A": "Queen Slime",
                "GrandParent1B": "King Jester Slime",
                "GrandParent2A": "Greater Platypunk",
                "GrandParent2B": "Splatypunk"
              },
              {
                "Result": "Greater Platypunk",
                "Parent1": "Platypunk",
                "Parent2": "King Slime"
              },
              {
                "Result": "Green Bogey",
                "Parent1": "Zamtasm",
                "Parent2": "Shadow"
              },
              {
                "Result": "Green Dragon",
                "Parent1": "Small Fry",
                "Parent2": "Ursa Major"
              },
              {
                "Result": "Gremlin",
                "Parent1": "Dragon Family (G)",
                "Parent2": "Demon Family (G)"
              },
              {
                "Result": "Greygnarl",
                "Parent1": "Royal Reptile",
                "Parent2": "Slionheart"
              },
              {
                "Result": "Grillerpillar",
                "Parent1": "Killerpillar",
                "Parent2": "Dancing Flame"
              },
              {
                "Result": "Grillerpillar",
                "Parent1": "Nature Family (C)",
                "Parent2": "Dragon Family (C)"
              },
              {
                "Result": "Grim Keeper",
                "Parent1": "Beleth",
                "Parent2": "Low Djinks"
              },
              {
                "Result": "Grim Keeper",
                "Parent1": "Demon Family (C)",
                "Parent2": "Undead Family (C)"
              },
              {
                "Result": "Grim Rider",
                "Parent1": "Harmour",
                "Parent2": "Skullrider"
              },
              {
                "Result": "Grim Rider",
                "Parent1": "Undead Family (D)",
                "Parent2": "Beast Family (D)"
              },
              {
                "Result": "Grincinerator",
                "Parent1": "Grinferno",
                "Parent2": "Brimstone Bulb"
              },
              {
                "Result": "Grincinerator",
                "Parent1": "Undead Family (C)",
                "Parent2": "Beast Family (C)"
              },
              {
                "Result": "Grinferno",
                "Parent1": "Undead Family (E)",
                "Parent2": "Dragon Family (E)"
              },
              {
                "Result": "Gripevine",
                "Parent1": "One-Man Army",
                "Parent2": "Dragonthorn"
              },
              {
                "Result": "Grotwyrm",
                "Parent1": "Flapdragon",
                "Parent2": "Putrefido"
              },
              {
                "Result": "Grotwyrm",
                "Parent1": "Undead Family (B)",
                "Parent2": "Dragon Family (B)"
              },
              {
                "Result": "Grrrgoyle",
                "Parent1": "Demon Family (B)",
                "Parent2": "Beast Family (B)"
              },
              {
                "Result": "Grrrgoyle",
                "Parent1": "Sculptrice",
                "Parent2": "Zamtasm"
              },
              {
                "Result": "Gryphon",
                "Parent1": "Silvapithecus",
                "Parent2": "Chimaera"
              },
              {
                "Result": "Guaardvark",
                "Parent1": "Beast Family (F)",
                "Parent2": "Undead Family (F)"
              },
              {
                "Result": "Guaardvark",
                "Parent1": "Bunicorn",
                "Parent2": "Stark Raven"
              },
              {
                "Result": "Hacksaurus",
                "Parent1": "Axesaurus",
                "Parent2": "Jowler"
              },
              {
                "Result": "Hacksaurus",
                "Parent1": "Dragon Family (B)",
                "Parent2": "Beast Family (B)"
              },
              {
                "Result": "Hades Condor",
                "Parent1": "Garuda",
                "Parent2": "Abyss Diver"
              },
              {
                "Result": "Ham Shamwitch",
                "Parent1": "Sham Hatwitch",
                "Parent2": "Drake Slime"
              },
              {
                "Result": "Hammerhood",
                "Parent1": "Stump Chump",
                "Parent2": "Mischievous Mole"
              },
              {
                "Result": "Hard-Boiled Eggsoskeleton",
                "Parent1": "Eggsoskeleton",
                "Parent2": "Mottle She-Slime"
              },
              {
                "Result": "Hard-Boiled Eggsoskeleton",
                "Parent1": "Material Family (B)",
                "Parent2": "Slime Family (B)"
              },
              {
                "Result": "Hargon",
                "GrandParent1A": "Atlas",
                "GrandParent1B": "Belial",
                "GrandParent2A": "Wrecktor",
                "GrandParent2B": "Pazuzu"
              },
              {
                "Result": "Harmour",
                "Parent1": "Phantom Fencer",
                "Parent2": "Material Family (Any)"
              },
              {
                "Result": "Hawk Man",
                "Parent1": "Beast Family (F)",
                "Parent2": "Demon Family (F)"
              },
              {
                "Result": "Hawk Man",
                "Parent1": "Stark Raven",
                "Parent2": "Beast Family (Any)"
              },
              {
                "Result": "Headless Horseman",
                "Parent1": "Dullahan",
                "Parent2": "Grim Rider"
              },
              {
                "Result": "Headless Horseman",
                "Parent1": "Undead Family (B)",
                "Parent2": "Material Family (B)"
              },
              {
                "Result": "Healslime",
                "Parent1": "Wing Slime",
                "Parent2": "Lunatick"
              },
              {
                "Result": "Heligator",
                "Parent1": "Croc-a-Bugle-Doo",
                "Parent2": "Tuskateer"
              },
              {
                "Result": "Heligator",
                "Parent1": "Dragon Family (C)",
                "Parent2": "Nature Family (C)"
              },
              {
                "Result": "Hell Gladiator",
                "Parent1": "Demon-at-arms",
                "Parent2": "Jugular joker"
              },
              {
                "Result": "Hell Niño",
                "Parent1": "Cumaulus",
                "Parent2": "Drake Slime"
              },
              {
                "Result": "Hellbound Hair-Raiser",
                "Parent1": "Hellbound Horror",
                "Parent2": "Paralyslicer"
              },
              {
                "Result": "Hellbound Horror",
                "Parent1": "Demon Family (F)",
                "Parent2": "Undead Family (F)"
              },
              {
                "Result": "Hellbound Horror",
                "Parent1": "Ghost",
                "Parent2": "Bodkin Archer"
              },
              {
                "Result": "Hellion",
                "Parent1": "Beast Family (C)",
                "Parent2": "Nature Family (C)"
              },
              {
                "Result": "Hellion",
                "Parent1": "Cheater Cheetah",
                "Parent2": "Skeleton Swordsman"
              },
              {
                "Result": "Hellspawn",
                "Parent1": "Soulspawn",
                "Parent2": "Blue Moon"
              },
              {
                "Result": "Hellspawn",
                "Parent1": "Undead Family (B)",
                "Parent2": "Nature Family (B)"
              },
              {
                "Result": "Hocus-Poker",
                "Parent1": "Demon Family (B)",
                "Parent2": "Slime Family (B)"
              },
              {
                "Result": "Hocus-Poker",
                "Parent1": "Hellbound Hair-Raiser",
                "Parent2": "Lump Shaman"
              },
              {
                "Result": "Hood",
                "Parent1": "Hammerhood",
                "Parent2": "Mischievous Mole"
              },
              {
                "Result": "Hooper Trooper",
                "Parent1": "Cyclown",
                "Parent2": "Dancing Devil"
              },
              {
                "Result": "Hooper Trooper",
                "Parent1": "Demon Family (E)",
                "Parent2": "Material Family (E)"
              },
              {
                "Result": "Horriflying Saucers",
                "Parent1": "Undead Family (F)",
                "Parent2": "Material Family (F)"
              },
              {
                "Result": "Horriflying Saucers",
                "Parent1": "Wax Murderer",
                "Parent2": "Dracky"
              },
              {
                "Result": "Hunter Mech",
                "Parent1": "Restless Armour",
                "Parent2": "Material Family (Any)"
              },
              {
                "Result": "Hyperboarean",
                "Parent1": "Orc King",
                "Parent2": "Warhog"
              },
              {
                "Result": "Hypothermion",
                "Parent1": "Beleth",
                "Parent2": "Undead Family (Any)"
              },
              {
                "Result": "Hypothermion",
                "Parent1": "Demon Family (D)",
                "Parent2": "Undead Family (D)"
              },
              {
                "Result": "Imp",
                "Parent1": "Blinkster",
                "Parent2": "Dracky"
              },
              {
                "Result": "Imp",
                "Parent1": "Demon Family (F)",
                "Parent2": "Slime Family (F)"
              },
              {
                "Result": "Infernal Serpent",
                "Parent1": "Boreal Serpent",
                "Parent2": "Tantamount"
              },
              {
                "Result": "Iron Maiden",
                "Parent1": "Succubat",
                "Parent2": "Pocus Poppet"
              },
              {
                "Result": "Iron Maiden",
                "Parent1": "Undead Family (E)",
                "Parent2": "Material Family (E)"
              },
              {
                "Result": "Iron Tortoise",
                "Parent1": "Armoured Wartoise",
                "Parent2": "Armoured Scorpion"
              },
              {
                "Result": "Iron Tortoise",
                "Parent1": "Dragon Family (B)",
                "Parent2": "Material Family (B)"
              },
              {
                "Result": "Jailcat",
                "Parent1": "Beast Family (E)",
                "Parent2": "Undead Family (E)"
              },
              {
                "Result": "Jailcat",
                "Parent1": "Cannonbrawler",
                "Parent2": "Candy Cat"
              },
              {
                "Result": "Jargon",
                "Parent1": "Airbagon",
                "Parent2": "Komodo"
              },
              {
                "Result": "Jargon",
                "Parent1": "Airbagon",
                "Parent2": "Beast Family (Any)"
              },
              {
                "Result": "Jargon",
                "Parent1": "Beast Family (F)",
                "Parent2": "Dragon Family (F)"
              },
              {
                "Result": "Jasper Unbound",
                "Parent1": "Lieutenant Goresby-Purrvis",
                "Parent2": "Dread Dragooner"
              },
              {
                "Result": "Jester Slime",
                "GrandParent1A": "Dark Slime",
                "GrandParent1B": "Jinkster",
                "GrandParent2A": "Angel Slime",
                "GrandParent2B": "Lump Shaman"
              },
              {
                "Result": "Jester Slime",
                "Parent1": "Slime Family (C)",
                "Parent2": "Undead Family (C)"
              },
              {
                "Result": "Jinkster",
                "Parent1": "Demon Family (E)",
                "Parent2": "Nature Family (E)"
              },
              {
                "Result": "Jinkster",
                "Parent1": "Pickayune",
                "Parent2": "Blinkster"
              },
              {
                "Result": "Jowler",
                "Parent1": "Beast Family (C)",
                "Parent2": "Dragon Family (C)"
              },
              {
                "Result": "Jugular joker",
                "Parent1": "Demon Family (B)",
                "Parent2": "Undead Family (B)"
              },
              {
                "Result": "Jugular joker",
                "Parent1": "Jinkster",
                "Parent2": "Maniacal Mole"
              },
              {
                "Result": "Jumping Jackal",
                "Parent1": "Beast Family (E)",
                "Parent2": "Dragon Family (E)"
              },
              {
                "Result": "Jumping Jackal",
                "Parent1": "Orc",
                "Parent2": "Great Sabrecub"
              },
              {
                "Result": "Khalamari Kid",
                "Parent1": "Slime Family (G)",
                "Parent2": "Nature Family (G)"
              },
              {
                "Result": "Killer Gila",
                "Parent1": "Dragon Family (G)",
                "Parent2": "Undead Family (G)"
              },
              {
                "Result": "Killerpillar",
                "Parent1": "Dragon Family (G)",
                "Parent2": "Nature Family (G)"
              },
              {
                "Result": "Killing Machine",
                "Parent1": "Hunter Mech",
                "Parent2": "Skeleton Swordsman"
              },
              {
                "Result": "Killing Machine",
                "Parent1": "Hunter Mech",
                "Parent2": "Knight Errant"
              },
              {
                "Result": "King Bubble Slime",
                "Parent1": "Behemoth Slime",
                "Parent2": "Bubble Slime"
              },
              {
                "Result": "King Bubble Slime",
                "Parent1": "Slime Family (D)",
                "Parent2": "Undead Family (D)"
              },
              {
                "Result": "King Cureslime",
                "Parent1": "Crème Caraslime",
                "Parent2": "Cureslime"
              },
              {
                "Result": "King Cureslime",
                "Parent1": "Slime Family (B)",
                "Parent2": "Nature Family (B)"
              },
              {
                "Result": "King Foo Dog",
                "Parent1": "Abracadabrador",
                "Parent2": "Crabber Dabber Doo"
              },
              {
                "Result": "King Foo Dog",
                "Parent1": "Material Family (B)",
                "Parent2": "Beast Family (B)"
              },
              {
                "Result": "King Hydra",
                "Parent1": "Orochi",
                "Parent2": "Tentacular"
              },
              {
                "Result": "King Jester Slime",
                "Parent1": "Dark King Slime",
                "Parent2": "Jester Slime"
              },
              {
                "Result": "King Jester Slime",
                "Parent1": "Slime Family (B)",
                "Parent2": "Undead Family (B)"
              },
              {
                "Result": "King Kelp",
                "Parent1": "Scarfish",
                "Parent2": "Woebergine"
              },
              {
                "Result": "King Slick Slime",
                "GrandParent1A": "King Bubble Slime",
                "GrandParent1B": "Slick Slime",
                "GrandParent2A": "Scuttle Slime",
                "GrandParent2B": "Magmalice"
              },
              {
                "Result": "King Slick Slime",
                "Parent1": "Slime Family (B)",
                "Parent2": "Demon Family (B)"
              },
              {
                "Result": "King Slime",
                "Parent1": "Behemoth Slime",
                "Parent2": "Behemoth Slime"
              },
              {
                "Result": "King Squid",
                "Parent1": "Octopot",
                "Parent2": "Liege Lizard"
              },
              {
                "Result": "Kisser",
                "Parent1": "Demon Family (D)",
                "Parent2": "Nature Family (D)"
              },
              {
                "Result": "Kisser",
                "Parent1": "Lips",
                "Parent2": "Morphean Mushroom"
              },
              {
                "Result": "Knight Abhorrent",
                "Parent1": "Knight Errant",
                "Parent2": "Bone Baron"
              },
              {
                "Result": "Knight Errant",
                "Parent1": "Demon Family (D)",
                "Parent2": "Material Family (D)"
              },
              {
                "Result": "Komodo",
                "Parent1": "Dragon Family (G)",
                "Parent2": "Beast Family (G)"
              },
              {
                "Result": "Krystalinda",
                "Parent1": "Dora-in-Grey",
                "Parent2": "Snowgre"
              },
              {
                "Result": "Lampling",
                "Parent1": "Wax Murderer",
                "Parent2": "Spitnik"
              },
              {
                "Result": "Leafy Larrikin",
                "Parent1": "Monolog",
                "Parent2": "Capsichum"
              },
              {
                "Result": "Leery Lout",
                "Parent1": "Demon Family (G)",
                "Parent2": "Material Family (G)"
              },
              {
                "Result": "Liege Lizard",
                "Parent1": "Dragon Family (C)",
                "Parent2": "Demon Family (C)"
              },
              {
                "Result": "Lieutenant Goreham-Hogg",
                "Parent1": "Mohawker",
                "Parent2": "Swingre"
              },
              {
                "Result": "Lieutenant Goresby-Purrvis",
                "Parent1": "Dark Sabrecat",
                "Parent2": "Ronin Raccoon"
              },
              {
                "Result": "Lieutenant Hootingham-Gore",
                "Parent1": "Hocus-Poker",
                "Parent2": "Gangleclaw"
              },
              {
                "Result": "Lips",
                "Parent1": "Drohl Drone",
                "Parent2": "Toady"
              },
              {
                "Result": "Liquid Metal Slime",
                "Parent1": "Metal Slime",
                "Parent2": "Metal Slime"
              },
              {
                "Result": "Living Statue",
                "Parent1": "Stone Golem",
                "Parent2": "Cloud Surfer"
              },
              {
                "Result": "Lord of the Dragovians",
                "Parent1": "Serpent of the Scales",
                "Parent2": "True Dragonlord"
              },
              {
                "Result": "Low Djinks",
                "Parent1": "Cloud Surfer",
                "Parent2": "Sugar Baddie"
              },
              {
                "Result": "Low Djinks",
                "Parent1": "Demon Family (D)",
                "Parent2": "Dragon Family (D)"
              },
              {
                "Result": "Lumbering Lizard",
                "Parent1": "Dragonthorn",
                "Parent2": "Drag Racer"
              },
              {
                "Result": "Lumbering Lizard",
                "Parent1": "Nature Family (E)",
                "Parent2": "Dragon Family (E)"
              },
              {
                "Result": "Lump Shaman",
                "Parent1": "Demon Family (E)",
                "Parent2": "Undead Family (E)"
              },
              {
                "Result": "Lump Shaman",
                "Parent1": "Lump Wizard",
                "Parent2": "Pocus Poppet"
              },
              {
                "Result": "Lump Wizard",
                "Parent1": "Demon Family (G)",
                "Parent2": "Undead Family (G)"
              },
              {
                "Result": "Lunatick",
                "Parent1": "Nature Family (G)",
                "Parent2": "Demon Family (G)"
              },
              {
                "Result": "Luneyetic",
                "Parent1": "Cross Eye",
                "Parent2": "Bloodbonnet"
              },
              {
                "Result": "Luneyetic",
                "Parent1": "Cross Eye",
                "Parent2": "Goobonce"
              },
              {
                "Result": "Macho Picchu",
                "Parent1": "Notso Macho",
                "Parent2": "Alarmour"
              },
              {
                "Result": "Mad Mollusk",
                "Parent1": "Killerpillar",
                "Parent2": "Lips"
              },
              {
                "Result": "Magmalice",
                "Parent1": "Dancing Flame",
                "Parent2": "Well Wisher"
              },
              {
                "Result": "Magmalice",
                "Parent1": "Rockbomb",
                "Parent2": "Dragon Family (Any)"
              },
              {
                "Result": "Malroth",
                "Parent1": "True Dragonlord",
                "Parent2": "Hargon"
              },
              {
                "Result": "Mandrake Major",
                "Parent1": "Dragon Family (E)",
                "Parent2": "Demon Family (E)"
              },
              {
                "Result": "Mandrake Major",
                "Parent1": "Raptile",
                "Parent2": "Restless Armour"
              },
              {
                "Result": "Mandrake Marshal",
                "Parent1": "Dragon Family (B)",
                "Parent2": "Nature Family (B)"
              },
              {
                "Result": "Mandrake Marshal",
                "Parent1": "Mandrake Major",
                "Parent2": "Phantom Swordsman"
              },
              {
                "Result": "Mangleclaw",
                "Parent1": "Chimaera",
                "Parent2": "Firn Fiend"
              },
              {
                "Result": "Maniacal Mole",
                "Parent1": "Beast Family (C)",
                "Parent2": "Material Family (C)"
              },
              {
                "Result": "Maniacal Mole",
                "Parent1": "Mischievous Mole",
                "Parent2": "Ripped Rabbit"
              },
              {
                "Result": "Marrow Escapee",
                "Parent1": "Dead Resident",
                "Parent2": "Corpsickle"
              },
              {
                "Result": "Mecha-Mynah",
                "Parent1": "Dragon Family (G)",
                "Parent2": "Material Family (G)"
              },
              {
                "Result": "Mechan-o'-Wyrm",
                "Parent1": "Metal Dragon",
                "Parent2": "Balhib"
              },
              {
                "Result": "Meowgician",
                "Parent1": "Beast Family (E)",
                "Parent2": "Demon Family (E)"
              },
              {
                "Result": "Meowgician",
                "Parent1": "Vampire Cat",
                "Parent2": "Demon Family (Any)"
              },
              {
                "Result": "Merman",
                "Parent1": "Demon Family (F)",
                "Parent2": "Nature Family (F)"
              },
              {
                "Result": "Metal Dragon",
                "Parent1": "Dragon Family (D)",
                "Parent2": "Material Family (D)"
              },
              {
                "Result": "Metal Dragon",
                "Parent1": "Lumbering Lizard",
                "Parent2": "Metal Slime"
              },
              {
                "Result": "Metal King Slime",
                "Parent1": "Liquid Metal Slime",
                "Parent2": "Liquid Metal Slime"
              },
              {
                "Result": "Metal Scorpion",
                "Parent1": "Armoured Scorpion",
                "Parent2": "Metal King Slime"
              },
              {
                "Result": "Metal Slime Knight",
                "Parent1": "Slime Family (C)",
                "Parent2": "Demon Family (C)"
              },
              {
                "Result": "Metal Slime Knight",
                "Parent1": "Slime Knight",
                "Parent2": "Metal Slime"
              },
              {
                "Result": "Mimic",
                "GrandParent1A": "Cannibox",
                "GrandParent1B": "Well Wisher",
                "GrandParent2A": "Cannibox",
                "GrandParent2B": "Bag o' Tricks"
              },
              {
                "Result": "Minidemon",
                "Parent1": "Demon Family (D)",
                "Parent2": "Slime Family (D)"
              },
              {
                "Result": "Minidemon",
                "Parent1": "Imp",
                "Parent2": "Drackolyte"
              },
              {
                "Result": "Mischievous Mole",
                "Parent1": "Beast Family (G)",
                "Parent2": "Material Family (G)"
              },
              {
                "Result": "Missing Lynx",
                "Parent1": "Great Sabercat",
                "Parent2": "Garuda"
              },
              {
                "Result": "Mitey Oak",
                "Parent1": "Slime Family (F)",
                "Parent2": "Nature Family (F)"
              },
              {
                "Result": "Mitey Oak",
                "Parent1": "Stump Chump",
                "Parent2": "Blinkster"
              },
              {
                "Result": "Mogus",
                "Parent1": "Beast Family (B)",
                "Parent2": "Slime Family (B)"
              },
              {
                "Result": "Mogus",
                "Parent1": "Meowgician",
                "Parent2": "Shadow Slime"
              },
              {
                "Result": "Mohawker",
                "Parent1": "Beast Family (B)",
                "Parent2": "Material Family (B)"
              },
              {
                "Result": "Mohawker",
                "Parent1": "Jowler",
                "Parent2": "Heligator"
              },
              {
                "Result": "Monolog",
                "Parent1": "Nature Family (F)",
                "Parent2": "Undead Family (F)"
              },
              {
                "Result": "Monolog",
                "Parent1": "Stump Chump",
                "Parent2": "Lunatick"
              },
              {
                "Result": "Moosifer",
                "Parent1": "Swingre",
                "Parent2": "Gryphon"
              },
              {
                "Result": "Mordegon, Lord of Shadows",
                "Parent1": "Jasper Unbound",
                "Parent2": "Krystalinda"
              },
              {
                "Result": "Morphean Mushroom",
                "Parent1": "Napir",
                "Parent2": "Funghoul"
              },
              {
                "Result": "Morphean Mushroom",
                "Parent1": "Undead Family (E)",
                "Parent2": "Nature Family (E)"
              },
              {
                "Result": "Mortamor",
                "GrandParent1A": "Murdaw",
                "GrandParent1B": "Überkilling Machine",
                "GrandParent2A": "Hacksaurus",
                "GrandParent2B": "Stout Troll"
              },
              {
                "Result": "Mottle She-Slime",
                "Parent1": "Mottle Slime",
                "Parent2": "Beshemoth Slime"
              },
              {
                "Result": "Mottle She-Slime",
                "Parent1": "Slime Family (C)",
                "Parent2": "Beast Family (C)"
              },
              {
                "Result": "Mottle Slime",
                "Parent1": "Beast Family (Any)",
                "Parent2": "Slime Family (Any)"
              },
              {
                "Result": "Mottle Slime",
                "Parent1": "She-Slime",
                "Parent2": "Great Sabrecub"
              },
              {
                "Result": "Mottle Slime",
                "Parent1": "Slime",
                "Parent2": "Beast Family (Any)"
              },
              {
                "Result": "Mouldy Slime",
                "Parent1": "Slime Family (E)",
                "Parent2": "Undead Family (E)"
              },
              {
                "Result": "Mouldy Slime",
                "Parent1": "Slimeshroom",
                "Parent2": "Muddy Hand"
              },
              {
                "Result": "Mouseflap",
                "Parent1": "Fat Rat",
                "Parent2": "Wing Slime"
              },
              {
                "Result": "Mud Mannequin",
                "Parent1": "Sacksquatch",
                "Parent2": "Woebergine"
              },
              {
                "Result": "Muddy Hand",
                "Parent1": "Sacksquatch",
                "Parent2": "Undead Family (Any)"
              },
              {
                "Result": "Muddy Hand",
                "Parent1": "Undead Family (F)",
                "Parent2": "Material Family (F)"
              },
              {
                "Result": "Mudraker",
                "Parent1": "Mud Mannequin",
                "Parent2": "Undead Family (Any)"
              },
              {
                "Result": "Mudraker",
                "Parent1": "Slime Family (F)",
                "Parent2": "Material Family (F)"
              },
              {
                "Result": "Mummy Boy",
                "Parent1": "Walking Corpse",
                "Parent2": "String Fella"
              },
              {
                "Result": "Murdaw",
                "Parent1": "Grrrgoyle",
                "Parent2": "Hell Gladiator"
              },
              {
                "Result": "Napir",
                "Parent1": "Beast Family (F)",
                "Parent2": "Material Family (F)"
              },
              {
                "Result": "Nardragon",
                "Parent1": "Dragon Family (G)",
                "Parent2": "Material Family (G)"
              },
              {
                "Result": "Ne'er-Do-Well",
                "Parent1": "Material Family (B)",
                "Parent2": "Dragon Family (B)"
              },
              {
                "Result": "Ne'er-Do-Well",
                "Parent1": "Well Wisher",
                "Parent2": "Sekerleton"
              },
              {
                "Result": "Nelgel the Netherfiend",
                "Parent1": "Razerburn",
                "Parent2": "Corvus"
              },
              {
                "Result": "Night Clubber",
                "Parent1": "Gigantes",
                "Parent2": "Pickayune"
              },
              {
                "Result": "Night Emperor",
                "Parent1": "Sunset Sultan",
                "Parent2": "Night Sneaker"
              },
              {
                "Result": "Night Knight",
                "Parent1": "Wight King",
                "Parent2": "Fright Knight"
              },
              {
                "Result": "Night Sneaker",
                "Parent1": "Skipper",
                "Parent2": "Night Emperor"
              },
              {
                "Result": "Nimzo",
                "GrandParent1A": "Bishop Ladja",
                "GrandParent1B": "Mechan-o'-Wyrm",
                "GrandParent2A": "Luneyetic",
                "GrandParent2B": "Bilhaw"
              },
              {
                "Result": "Noble Gasbagon",
                "Parent1": "Dragon Family (C)",
                "Parent2": "Slime Family (C)"
              },
              {
                "Result": "Noble Gasbagon",
                "Parent1": "Saltwater Stallion",
                "Parent2": "Gasbagon"
              },
              {
                "Result": "Nokturnus",
                "GrandParent1A": "Mortamor",
                "GrandParent1B": "Ramia",
                "GrandParent2A": "The Almighty",
                "GrandParent2B": "Lord of the Dragovians"
              },
              {
                "Result": "Notso Macho",
                "Parent1": "Beast Family (C)",
                "Parent2": "Demon Family (C)"
              },
              {
                "Result": "Notso Macho",
                "Parent1": "Paralyslicer",
                "Parent2": "Ripped Rabbit"
              },
              {
                "Result": "Octopot",
                "Parent1": "Nature Family (E)",
                "Parent2": "Demon Family (E)"
              },
              {
                "Result": "Octopot",
                "Parent1": "Orc",
                "Parent2": "Suckling Ocker"
              },
              {
                "Result": "Odd Cob",
                "Parent1": "Cruelcumber",
                "Parent2": "Undead Family (Any)"
              },
              {
                "Result": "Odd Cob",
                "Parent1": "Lunatick",
                "Parent2": "Capsichum"
              },
              {
                "Result": "Odd Cob",
                "Parent1": "Nature Family (F)",
                "Parent2": "Undead Family (F)"
              },
              {
                "Result": "Ogre",
                "Parent1": "Brownie",
                "Parent2": "Demon Family (Any)"
              },
              {
                "Result": "Ogre",
                "Parent1": "Cannonbrawler",
                "Parent2": "Hood"
              },
              {
                "Result": "One-Man Army",
                "Parent1": "Skeleton Swordsman",
                "Parent2": "Phantom Swordsman"
              },
              {
                "Result": "Onion Slime",
                "Parent1": "Buddy Slime",
                "Parent2": "Ornery Onion"
              },
              {
                "Result": "Onion Slime",
                "Parent1": "Fright Bulb",
                "Parent2": "Nature Family (Any)"
              },
              {
                "Result": "Onion Slime",
                "Parent1": "Slime Family (F)",
                "Parent2": "Nature Family (F)"
              },
              {
                "Result": "Orc",
                "Parent1": "Beast Family (F)",
                "Parent2": "Nature Family (F)"
              },
              {
                "Result": "Orc",
                "Parent1": "Sham Hatwitch",
                "Parent2": "Nature Family (Any)"
              },
              {
                "Result": "Orc King",
                "Parent1": "Orc",
                "Parent2": "Cheater Cheetah"
              },
              {
                "Result": "Orgodemir",
                "GrandParent1A": "Macho Picchu",
                "GrandParent1B": "The Time Being",
                "GrandParent2A": "Night Knight",
                "GrandParent2B": "Pandora's Box"
              },
              {
                "Result": "Ornery Onion",
                "Parent1": "Nature Family (G)",
                "Parent2": "Demon Family (G)"
              },
              {
                "Result": "Orochi",
                "Parent1": "Wyrtoise",
                "Parent2": "Ursa Mega"
              },
              {
                "Result": "Overkilling Machine",
                "Parent1": "Killing Machine",
                "Parent2": "Jugular joker"
              },
              {
                "Result": "Overtoad",
                "Parent1": "Toady",
                "Parent2": "Spinchilla"
              },
              {
                "Result": "Palooka Prawn",
                "Parent1": "Crabid",
                "Parent2": "Material Family (Any)"
              },
              {
                "Result": "Palooka Prawn",
                "Parent1": "Nature Family (D)",
                "Parent2": "Material Family (D)"
              },
              {
                "Result": "Pan Piper",
                "Parent1": "Demon Family (G)",
                "Parent2": "Beast Family (G)"
              },
              {
                "Result": "Pandora's Box",
                "Parent1": "Mimic",
                "Parent2": "Ne'er-Do-Well"
              },
              {
                "Result": "Paralyslicer",
                "Parent1": "Erazor Blade",
                "Parent2": "Scornet"
              },
              {
                "Result": "Paralyslicer",
                "Parent1": "Material Family (D)",
                "Parent2": "Demon Family (D)"
              },
              {
                "Result": "Parched Peckerel",
                "Parent1": "Cactiball",
                "Parent2": "Weaken Beakon"
              },
              {
                "Result": "Pasty Pastry",
                "Parent1": "Goonache Goodie",
                "Parent2": "Bongo Fandango"
              },
              {
                "Result": "Pazuzu",
                "Parent1": "Silvapithecus",
                "Parent2": "Buntzenberner"
              },
              {
                "Result": "Peeper",
                "Parent1": "Winky",
                "Parent2": "Pocus Poppet"
              },
              {
                "Result": "Phantom Fencer",
                "Parent1": "Shadow",
                "Parent2": "Stabosaur"
              },
              {
                "Result": "Phantom Swordsman",
                "Parent1": "Phantom Fencer",
                "Parent2": "Bloody Hand"
              },
              {
                "Result": "Phantom Swordsman",
                "Parent1": "Undead Family (C)",
                "Parent2": "Material Family (C)"
              },
              {
                "Result": "Phoenix",
                "Parent1": "Belisha Beakon",
                "Parent2": "Tartarus Eagle"
              },
              {
                "Result": "Pickayune",
                "Parent1": "Demon Family (F)",
                "Parent2": "Dragon Family (F)"
              },
              {
                "Result": "Pickayune",
                "Parent1": "Picksy",
                "Parent2": "Lampling"
              },
              {
                "Result": "Picksy",
                "Parent1": "Slime Family (G)",
                "Parent2": "Demon Family (G)"
              },
              {
                "Result": "Platypunk",
                "Parent1": "Bludgerigar",
                "Parent2": "Teeny Sanguini"
              },
              {
                "Result": "Pocus Poppet",
                "Parent1": "Demon Family (F)",
                "Parent2": "Material Family (F)"
              },
              {
                "Result": "Pogoin' Penguin",
                "Parent1": "Dragon Family (F)",
                "Parent2": "Nature Family (F)"
              },
              {
                "Result": "Pogoin' Penguin",
                "Parent1": "Stark Raven",
                "Parent2": "Skipper"
              },
              {
                "Result": "Powie Yowie",
                "Parent1": "Platypunk",
                "Parent2": "Demon Family (Any)"
              },
              {
                "Result": "Powie Yowie",
                "Parent1": "Snowmangler",
                "Parent2": "Platypunk"
              },
              {
                "Result": "Prancing Pillar",
                "Parent1": "Lampling",
                "Parent2": "Pocus Poppet"
              },
              {
                "Result": "Prism peacock",
                "GrandParent1A": "Firebird",
                "GrandParent1B": "Phoenix",
                "GrandParent2A": "Snowbird",
                "GrandParent2B": "Gangleclaw"
              },
              {
                "Result": "Pruslas",
                "Parent1": "Balzack",
                "Parent2": "Metal Scorpion"
              },
              {
                "Result": "Psaro the Manslayer",
                "GrandParent1A": "Rashaverak",
                "GrandParent1B": "Aamon",
                "GrandParent2A": "Pruslas",
                "GrandParent2B": "Barbatos"
              },
              {
                "Result": "Pteranodon",
                "Parent1": "Dragon Family (G)",
                "Parent2": "Demon Family (G)"
              },
              {
                "Result": "Puffpoise",
                "Parent1": "Nature Family (E)",
                "Parent2": "Slime Family (E)"
              },
              {
                "Result": "Purrgatroyd",
                "Parent1": "Mogus",
                "Parent2": "Robin 'ood"
              },
              {
                "Result": "Putrefido",
                "Parent1": "Beast Family (G)",
                "Parent2": "Undead Family (G)"
              },
              {
                "Result": "Queen Slime",
                "Parent1": "King Cureslime",
                "Parent2": "Angel Slime"
              },
              {
                "Result": "Rabid Rector",
                "Parent1": "The Time Being",
                "Parent2": "Goomulonimbus"
              },
              {
                "Result": "Ramia",
                "GrandParent1A": "Xenlon",
                "GrandParent1B": "Great Keeper",
                "GrandParent2A": "Phoenix",
                "GrandParent2B": "Fluffy"
              },
              {
                "Result": "Raptile",
                "Parent1": "Dragon Family (F)",
                "Parent2": "Slime Family (F)"
              },
              {
                "Result": "Raptile",
                "Parent1": "Vegandragora",
                "Parent2": "Bag o' Laughs"
              },
              {
                "Result": "Rashaverak",
                "Parent1": "Drakulard",
                "Parent2": "Hellspawn"
              },
              {
                "Result": "Ratatattack",
                "Parent1": "Mouseflap",
                "Parent2": "Guaardvark"
              },
              {
                "Result": "Razerburn",
                "Parent1": "Mohawker",
                "Parent2": "Purrgatroyd"
              },
              {
                "Result": "Restless Armour",
                "Parent1": "Slime Knight",
                "Parent2": "Bambooligan"
              },
              {
                "Result": "Rhapthorne",
                "Parent1": "Dhoulmagus",
                "Parent2": "Evil Sir Leopold"
              },
              {
                "Result": "Rhinoceraxe",
                "Parent1": "Ursa Major",
                "Parent2": "Material Family (Any)"
              },
              {
                "Result": "Rhinoceraxe",
                "Parent1": "Ursa Major",
                "Parent2": "Axesaurus"
              },
              {
                "Result": "Ripped Rabbit",
                "Parent1": "Robber Rabbit",
                "Parent2": "Wild Slime"
              },
              {
                "Result": "Robber Rabbit",
                "Parent1": "Bunicorn",
                "Parent2": "Demon Family (Any)"
              },
              {
                "Result": "Robber Rabbit",
                "Parent1": "Mischievous Mole",
                "Parent2": "Bunicorn"
              },
              {
                "Result": "Rockbomb",
                "Parent1": "Material Family (E)",
                "Parent2": "Demon Family (E)"
              },
              {
                "Result": "Rockin' Rockhopper",
                "Parent1": "Hooper Trooper",
                "Parent2": "Pogoin' Penguin"
              },
              {
                "Result": "Rockin' Rockhopper",
                "Parent1": "Nature Family (D)",
                "Parent2": "Demon Family (D)"
              },
              {
                "Result": "Roistering Rooster",
                "Parent1": "Bantamweight",
                "Parent2": "Saltwater Stallion"
              },
              {
                "Result": "Roistering Rooster",
                "Parent1": "Nature Family (C)",
                "Parent2": "Beast Family (C)"
              },
              {
                "Result": "Ronin Raccoon",
                "Parent1": "Boppin' Badger",
                "Parent2": "Mandrake Marshal"
              },
              {
                "Result": "Roseguardin",
                "Parent1": "Grim Rider",
                "Parent2": "Restless Armour"
              },
              {
                "Result": "Rotten Cotton",
                "Parent1": "Feralball",
                "Parent2": "Powie Yowie"
              },
              {
                "Result": "Royal Reptile",
                "Parent1": "Liege Lizard",
                "Parent2": "Great Dragon"
              },
              {
                "Result": "Rubble Slime",
                "Parent1": "Mottle Slime",
                "Parent2": "Mudraker"
              },
              {
                "Result": "Rubble Slime",
                "Parent1": "Slime Family (E)",
                "Parent2": "Material Family (E)"
              },
              {
                "Result": "Saccharine Sacksquatch",
                "Parent1": "Sacksquatch",
                "Parent2": "Scornet"
              },
              {
                "Result": "Sacksquatch",
                "Parent1": "Undead Family (G)",
                "Parent2": "Material Family (G)"
              },
              {
                "Result": "Saltwater Stallion",
                "Parent1": "Briny Bronco",
                "Parent2": "Octopot"
              },
              {
                "Result": "Saltwater Stallion",
                "Parent1": "Dragon Family (D)",
                "Parent2": "Slime Family (D)"
              },
              {
                "Result": "Scallop Slime",
                "Parent1": "Slime Family (G)",
                "Parent2": "Material Family (G)"
              },
              {
                "Result": "Scarfish",
                "Parent1": "Funghoul",
                "Parent2": "Khalamari Kid"
              },
              {
                "Result": "Scarfish",
                "Parent1": "Slime Family (F)",
                "Parent2": "Undead Family (F)"
              },
              {
                "Result": "Scissor Beatle",
                "Parent1": "Nature Family (F)",
                "Parent2": "Material Family (F)"
              },
              {
                "Result": "Scornet",
                "Parent1": "Nature Family (E)",
                "Parent2": "Undead Family (E)"
              },
              {
                "Result": "Scornet",
                "Parent1": "Odd Cob",
                "Parent2": "Scissor Beatle"
              },
              {
                "Result": "Scruffy",
                "Parent1": "Grandpa Slime",
                "Parent2": "Greater Platypink"
              },
              {
                "Result": "Scruffy",
                "Parent1": "Grandpa Slime",
                "Parent2": "Snipevine"
              },
              {
                "Result": "Sculptrice",
                "Parent1": "Weartiger",
                "Parent2": "Prancing Pillar"
              },
              {
                "Result": "Scuttle Slime",
                "Parent1": "Slime Family (D)",
                "Parent2": "Nature Family (D)"
              },
              {
                "Result": "Scuttle Slime",
                "Parent1": "Snail Slime",
                "Parent2": "Slick Slime"
              },
              {
                "Result": "See Urchin",
                "Parent1": "Lunatick",
                "Parent2": "Khalamari Kid"
              },
              {
                "Result": "Sekerleton",
                "Parent1": "Skeleton Soldier",
                "Parent2": "Cursed Crooner"
              },
              {
                "Result": "Sekerleton",
                "Parent1": "Undead Family (C)",
                "Parent2": "Demon Family (C)"
              },
              {
                "Result": "Serpent of the Scales",
                "Parent1": "Green Dragon",
                "Parent2": "Goomulonimbus"
              },
              {
                "Result": "Shadow",
                "Parent1": "Hellbound Horror",
                "Parent2": "Spitnik"
              },
              {
                "Result": "Shadow Slime",
                "Parent1": "Slime",
                "Parent2": "Hypothermion"
              },
              {
                "Result": "Shadow Slime",
                "Parent1": "Slime Family (C)",
                "Parent2": "Dragon Family (C)"
              },
              {
                "Result": "Sham Hatwitch",
                "Parent1": "Beast Family (G)",
                "Parent2": "Dragon Family (G)"
              },
              {
                "Result": "Shell Slime",
                "Parent1": "Slime Family (G)",
                "Parent2": "Beast Family (G)"
              },
              {
                "Result": "She-Slime",
                "Parent1": "Slime",
                "Parent2": "Firespirit"
              },
              {
                "Result": "She-Slime",
                "Parent1": "Slime Family (F)",
                "Parent2": "Demon Family (F)"
              },
              {
                "Result": "Shivery Shrubbery",
                "Parent1": "Freezing Fog",
                "Parent2": "Leafy Larrikin"
              },
              {
                "Result": "Shivery Shrubbery",
                "Parent1": "Material Family (D)",
                "Parent2": "Slime Family (D)"
              },
              {
                "Result": "Shogum",
                "Parent1": "Beshemoth Slime",
                "Parent2": "Metal Slime Knight"
              },
              {
                "Result": "Shogum",
                "Parent1": "Slime Family (B)",
                "Parent2": "Beast Family (B)"
              },
              {
                "Result": "Silvapithecus",
                "Parent1": "Demon Family (D)",
                "Parent2": "Beast Family (D)"
              },
              {
                "Result": "Silvapithecus",
                "Parent1": "Hawk Man",
                "Parent2": "Meowgician"
              },
              {
                "Result": "Silver Serpent",
                "Parent1": "Flapdragon",
                "Parent2": "Metal Scorpion"
              },
              {
                "Result": "Sintaur",
                "Parent1": "Demon Family (C)",
                "Parent2": "Dragon Family (C)"
              },
              {
                "Result": "Sintaur",
                "Parent1": "Rhinoceraxe",
                "Parent2": "Ewwnicorn"
              },
              {
                "Result": "Skelegon",
                "Parent1": "Grotwyrm",
                "Parent2": "Marrow Escapee"
              },
              {
                "Result": "Skeleton",
                "Parent1": "Leery Lout",
                "Parent2": "Firespirit"
              },
              {
                "Result": "Skeleton Soldier",
                "Parent1": "Skeleton",
                "Parent2": "Restless Armour"
              },
              {
                "Result": "Skeleton Soldier",
                "Parent1": "Undead Family (E)",
                "Parent2": "Demon Family (E)"
              },
              {
                "Result": "Skeleton Swordsman",
                "Parent1": "Grim Rider",
                "Parent2": "Demon Family (Any)"
              },
              {
                "Result": "Skeleton Swordsman",
                "Parent1": "Skeleton Soldier",
                "Parent2": "Skeleton Soldier"
              },
              {
                "Result": "Skellyfish",
                "Parent1": "Octopot",
                "Parent2": "Bone Idol"
              },
              {
                "Result": "Skellyfish",
                "Parent1": "Undead Family (C)",
                "Parent2": "Slime Family (C)"
              },
              {
                "Result": "Skipper",
                "Parent1": "Winky",
                "Parent2": "Pan Piper"
              },
              {
                "Result": "Skullrider",
                "Parent1": "Dragon Family (F)",
                "Parent2": "Undead Family (F)"
              },
              {
                "Result": "Skullrider",
                "Parent1": "Skeleton",
                "Parent2": "Killer Gila"
              },
              {
                "Result": "Slick Slime",
                "Parent1": "Bubble Slime",
                "Parent2": "Box Slime"
              },
              {
                "Result": "Slime Knight",
                "Parent1": "Slime Stack",
                "Parent2": "Leery Lout"
              },
              {
                "Result": "Slime Snack",
                "Parent1": "Cococoa Blobelisk",
                "Parent2": "Bag o' Sweets"
              },
              {
                "Result": "Slime Snack",
                "Parent1": "Slime Family (B)",
                "Parent2": "Material Family (B)"
              },
              {
                "Result": "Slime Stack",
                "Parent1": "Slime Family (F)",
                "Parent2": "Material Family (F)"
              },
              {
                "Result": "Slimecicle",
                "Parent1": "Scuttle Slime",
                "Parent2": "Freezing Fog"
              },
              {
                "Result": "Slimeshroom",
                "Parent1": "Slime Family (G)",
                "Parent2": "Undead Family (G)"
              },
              {
                "Result": "Slionheart",
                "Parent1": "Shogum",
                "Parent2": "Superior Slime"
              },
              {
                "Result": "Small Fry",
                "Parent1": "Slime Family (G)",
                "Parent2": "Dragon Family (G)"
              },
              {
                "Result": "Snail Slime",
                "Parent1": "Shell Slime",
                "Parent2": "Mad Mollusk"
              },
              {
                "Result": "Snipevine",
                "Parent1": "Gripevine",
                "Parent2": "Cetacean Sorcerer"
              },
              {
                "Result": "Snowbird",
                "Parent1": "Tartarus Eagle",
                "Parent2": "Blizzybody"
              },
              {
                "Result": "Snowgre",
                "Parent1": "Coralossus",
                "Parent2": "Blizzybody"
              },
              {
                "Result": "Snowgre",
                "Parent1": "Material Family (B)",
                "Parent2": "Nature Family (B)"
              },
              {
                "Result": "Snowmangler",
                "Parent1": "Slime Family (F)",
                "Parent2": "Undead Family (F)"
              },
              {
                "Result": "Soft Serve Spook",
                "Parent1": "Slime Family (G)",
                "Parent2": "Undead Family (G)"
              },
              {
                "Result": "Soulspawn",
                "Parent1": "Undead Family (D)",
                "Parent2": "Demon Family (D)"
              },
              {
                "Result": "Soy Soldier",
                "Parent1": "Corpsickle",
                "Parent2": "Beanie Meanie"
              },
              {
                "Result": "Spiked Hare",
                "Parent1": "Bunicorn",
                "Parent2": "Napir"
              },
              {
                "Result": "Spinchilla",
                "Parent1": "Cyclown",
                "Parent2": "Wyrtle"
              },
              {
                "Result": "Spiny Slime",
                "Parent1": "Slime Family (E)",
                "Parent2": "Beast Family (E)"
              },
              {
                "Result": "Spiny Slime",
                "Parent1": "Snowmangler",
                "Parent2": "Disfigurine"
              },
              {
                "Result": "Spitnik",
                "Parent1": "Demon Family (G)",
                "Parent2": "Material Family (G)"
              },
              {
                "Result": "Spitzfire",
                "Parent1": "Pteranodon",
                "Parent2": "Foo Dog"
              },
              {
                "Result": "Splatypunk",
                "Parent1": "Beast Family (E)",
                "Parent2": "Nature Family (E)"
              },
              {
                "Result": "Splatypunk",
                "Parent1": "Platypunk",
                "Parent2": "Guaardvark"
              },
              {
                "Result": "Sprite Bulb",
                "Parent1": "Fright Bulb",
                "Parent2": "Luminous Lampling"
              },
              {
                "Result": "Stabosaur",
                "Parent1": "Dragon Family (E)",
                "Parent2": "Material Family (E)"
              },
              {
                "Result": "Stabosaur",
                "Parent1": "Erazor Blade",
                "Parent2": "Nardragon"
              },
              {
                "Result": "Stark Raven",
                "Parent1": "Nature Family (G)",
                "Parent2": "Undead Family (G)"
              },
              {
                "Result": "Stone Golem",
                "Parent1": "Chocolate Golem",
                "Parent2": "Rubble Slime"
              },
              {
                "Result": "Stout Troll",
                "Parent1": "Boss Troll",
                "Parent2": "Noble Gasbagon"
              },
              {
                "Result": "String Fella",
                "Parent1": "Bag o' Laughs",
                "Parent2": "Leery Lout"
              },
              {
                "Result": "Stump Chump",
                "Parent1": "Nature Family (G)",
                "Parent2": "Undead Family (G)"
              },
              {
                "Result": "Succubat",
                "Parent1": "Demon Family (F)",
                "Parent2": "Beast Family (F)"
              },
              {
                "Result": "Suckling Ocker",
                "Parent1": "Khalamari Kid",
                "Parent2": "Khalamari Kid"
              },
              {
                "Result": "Sugar Baddie",
                "Parent1": "Dessert Demon",
                "Parent2": "Fromage Fey"
              },
              {
                "Result": "Sugar Baddie",
                "Parent1": "Dessert Demon",
                "Parent2": "Flurry Fiend"
              },
              {
                "Result": "Sugarstar Slime",
                "Parent1": "Spiny Slime",
                "Parent2": "Fromage Fray"
              },
              {
                "Result": "Sunset Sultan",
                "Parent1": "Vampire Cat",
                "Parent2": "Spitnik"
              },
              {
                "Result": "Superior Slime",
                "Parent1": "Wild Slime",
                "Parent2": "Mohawker"
              },
              {
                "Result": "Sweaty Yeti",
                "Parent1": "Beast Family (D)",
                "Parent2": "Undead Family (D)"
              },
              {
                "Result": "Sweaty Yeti",
                "Parent1": "Powie Yowie",
                "Parent2": "Parched Peckerel"
              },
              {
                "Result": "Swingre",
                "Parent1": "Demon Family (C)",
                "Parent2": "Material Family (C)"
              },
              {
                "Result": "Swingre",
                "Parent1": "Ogre",
                "Parent2": "Low Djinks"
              },
              {
                "Result": "Tantamount",
                "Parent1": "Beast Family (B)",
                "Parent2": "Dragon Family (B)"
              },
              {
                "Result": "Tantamount",
                "Parent1": "Ewwnicorn",
                "Parent2": "Flamethrower"
              },
              {
                "Result": "Tartarus Eagle",
                "Parent1": "Hades Condor",
                "Parent2": "Gryphon"
              },
              {
                "Result": "Teeny Sanguini",
                "Parent1": "Demon Family (G)",
                "Parent2": "Beast Family (G)"
              },
              {
                "Result": "Tentacular",
                "Parent1": "One-Man Army",
                "Parent2": "King Squid"
              },
              {
                "Result": "The Almighty",
                "Parent1": "Orgodemir",
                "Parent2": "Emperor Slime"
              },
              {
                "Result": "The Darkling",
                "Parent1": "Mordegon, Lord of Shadows",
                "Parent2": "Scruffy"
              },
              {
                "Result": "The Dragonlord",
                "Parent1": "Knight Abhorrent",
                "Parent2": "Cosmic Chimaera"
              },
              {
                "Result": "The Time Being",
                "Parent1": "Jinkster",
                "Parent2": "Togre"
              },
              {
                "Result": "The Trauminator",
                "Parent1": "Overkilling Machine",
                "Parent2": "A3G15"
              },
              {
                "Result": "Toady",
                "Parent1": "Bunicorn",
                "Parent2": "Khalamari Kid"
              },
              {
                "Result": "Togre",
                "Parent1": "Demon Family (C)",
                "Parent2": "Beast Family (C)"
              },
              {
                "Result": "Tortoceratops",
                "Parent1": "Armoured Wartoise",
                "Parent2": "Drag Racer"
              },
              {
                "Result": "Tortoceratops",
                "Parent1": "Dragon Family (E)",
                "Parent2": "Beast Family (E)"
              },
              {
                "Result": "Tortured Soul",
                "Parent1": "Psaro's Pawn",
                "Parent2": "Dead Resident"
              },
              {
                "Result": "Treeface",
                "Parent1": "Stump Chump",
                "Parent2": "Brollygagger"
              },
              {
                "Result": "Treevil",
                "Parent1": "Treeface",
                "Parent2": "Bloody Hand"
              },
              {
                "Result": "Treevil",
                "Parent1": "Undead Family (C)",
                "Parent2": "Nature Family (C)"
              },
              {
                "Result": "True Dragonlord",
                "Parent1": "The Dragonlord",
                "Parent2": "Dread Dragon"
              },
              {
                "Result": "Tuffpoise",
                "Parent1": "Fandangow",
                "Parent2": "Puffpoise"
              },
              {
                "Result": "Tuffpoise",
                "Parent1": "Nature Family (B)",
                "Parent2": "Slime Family (B)"
              },
              {
                "Result": "Tufty Tot",
                "Parent1": "Mitey Oak",
                "Parent2": "Ewwnicorn"
              },
              {
                "Result": "Tufty Tot",
                "Parent1": "Nature Family (C)",
                "Parent2": "Slime Family (C)"
              },
              {
                "Result": "Tundragster",
                "Parent1": "Drag Racer",
                "Parent2": "Freezing Fog"
              },
              {
                "Result": "Tundragster",
                "Parent1": "Dragon Family (D)",
                "Parent2": "Nature Family (D)"
              },
              {
                "Result": "Tuskateer",
                "Parent1": "Drakularge",
                "Parent2": "Merman"
              },
              {
                "Result": "Tuskateer",
                "Parent1": "Nature Family (D)",
                "Parent2": "Beast Family (D)"
              },
              {
                "Result": "Tyrannoceratops",
                "Parent1": "Dragon Family (C)",
                "Parent2": "Material Family (C)"
              },
              {
                "Result": "Tyrannoceratops",
                "Parent1": "Tortoceratops",
                "Parent2": "Magmalice"
              },
              {
                "Result": "Überkilling Machine",
                "Parent1": "The Trauminator",
                "Parent2": "Iron Tortoise"
              },
              {
                "Result": "Umbra",
                "Parent1": "Demon-at-arms",
                "Parent2": "Green Bogey"
              },
              {
                "Result": "Ursa Major",
                "Parent1": "Antguzzler",
                "Parent2": "Ogre"
              },
              {
                "Result": "Ursa Mega",
                "Parent1": "Beast Family (B)",
                "Parent2": "Undead Family (B)"
              },
              {
                "Result": "Ursa Mega",
                "Parent1": "Ursa Major",
                "Parent2": "Sintaur"
              },
              {
                "Result": "Vampire Cat",
                "Parent1": "Beast Family (F)",
                "Parent2": "Dragon Family (F)"
              },
              {
                "Result": "Vampire Cat",
                "Parent1": "Candy Cat",
                "Parent2": "Mouseflap"
              },
              {
                "Result": "Vegandragora",
                "Parent1": "Fright Bulb",
                "Parent2": "Damselfly"
              },
              {
                "Result": "Walking Corpse",
                "Parent1": "Beast Family (F)",
                "Parent2": "Undead Family (F)"
              },
              {
                "Result": "Walking Corpse",
                "Parent1": "Putrefido",
                "Parent2": "Skeleton"
              },
              {
                "Result": "Warhog",
                "Parent1": "Bullfinch",
                "Parent2": "Mandrake Major"
              },
              {
                "Result": "Warhog",
                "Parent1": "Mandrake Major",
                "Parent2": "Beast Family (Any)"
              },
              {
                "Result": "Wax Murderer",
                "Parent1": "Undead Family (G)",
                "Parent2": "Material Family (G)"
              },
              {
                "Result": "Weaken Beakon",
                "Parent1": "Bullfinch",
                "Parent2": "Putrefido"
              },
              {
                "Result": "Weartiger",
                "Parent1": "Mummy Boy",
                "Parent2": "Beast Family (Any)"
              },
              {
                "Result": "Well Wisher",
                "Parent1": "Material Family (E)",
                "Parent2": "Dragon Family (E)"
              },
              {
                "Result": "Whizzard",
                "Parent1": "Blinkster",
                "Parent2": "Lump Wizard"
              },
              {
                "Result": "Wight King",
                "Parent1": "Tortured Soul",
                "Parent2": "King Slick Slime"
              },
              {
                "Result": "Wild Slime",
                "Parent1": "Feral Slime",
                "Parent2": "Spiked Hare"
              },
              {
                "Result": "Wild Slime",
                "Parent1": "Slime Family (D)",
                "Parent2": "Beast Family (D)"
              },
              {
                "Result": "Wing Slime",
                "Parent1": "Slime Family (G)",
                "Parent2": "Dragon Family (G)"
              },
              {
                "Result": "Winky",
                "Parent1": "String Fella",
                "Parent2": "Lunatick"
              },
              {
                "Result": "Woebergine",
                "Parent1": "Fright Bulb",
                "Parent2": "Ornery Onion"
              },
              {
                "Result": "Wrecktor",
                "Parent1": "Demon-at-arms",
                "Parent2": "Hocus-Poker"
              },
              {
                "Result": "Wyrmhole Dragon",
                "Parent1": "Silver Serpent",
                "Parent2": "Clawvus"
              },
              {
                "Result": "Wyrtle",
                "Parent1": "Armoured Wartoise",
                "Parent2": "Beast Family (Any)"
              },
              {
                "Result": "Wyrtle",
                "Parent1": "Armoured Wartoise",
                "Parent2": "Flython"
              },
              {
                "Result": "Wyrtle",
                "Parent1": "Dragon Family (E)",
                "Parent2": "Slime Family (E)"
              },
              {
                "Result": "Wyrtoise",
                "Parent1": "Wyrtle",
                "Parent2": "Overtoad"
              },
              {
                "Result": "Wyvern",
                "Parent1": "Dragon Family (D)",
                "Parent2": "Beast Family (D)"
              },
              {
                "Result": "Wyvern",
                "Parent1": "Pteranodon",
                "Parent2": "Drakularge"
              },
              {
                "Result": "Xenlon",
                "Parent1": "Abyssal Dragon",
                "Parent2": "Infernal Serpent"
              },
              {
                "Result": "Zamtasm",
                "Parent1": "Float-o-Copier",
                "Parent2": "Soulspawn"
              },
              {
                "Result": "Zaptile",
                "Parent1": "Nature Family (D)",
                "Parent2": "Dragon Family (D)"
              },
              {
                "Result": "Zaptile",
                "Parent1": "Raptile",
                "Parent2": "Scornet"
              },
              {
                "Result": "Zoma",
                "GrandParent1A": "King Hydra",
                "GrandParent1B": "Malroth",
                "GrandParent2A": "Bones of Baramos",
                "GrandParent2B": "Calasmos"
              }
            ]
            """;

        /// <summary>
        /// All egg types in the game.
        /// </summary>
        public const string EggTypeJsonString = """
                        [
              {
                "EggTypeId": 3,
                "Name": "Gold",
                "Identifier": "gold",
                "JapaneseName": "金",
                "LowerEchelonChance": 10.000,
                "MiddleEchelonChance": 15.000,
                "UpperEchelonChance": 30.000
              },
              {
                "EggTypeId": 4,
                "Name": "Rainbow",
                "Identifier": "rainbow",
                "JapaneseName": "虹",
                "LowerEchelonChance": 3.000,
                "MiddleEchelonChance": 5.000,
                "UpperEchelonChance": 20.000
              },
              {
                "EggTypeId": 5,
                "Name": "Rainbow - Post Game Only",
                "Identifier": "rainbowp",
                "JapaneseName": "虹",
                "LowerEchelonChance": 3.000,
                "MiddleEchelonChance": 5.000,
                "UpperEchelonChance": 20.000
              },
              {
                "EggTypeId": 2,
                "Name": "Silver",
                "Identifier": "silver",
                "JapaneseName": "銀",
                "LowerEchelonChance": 27.000,
                "MiddleEchelonChance": 40.000,
                "UpperEchelonChance": 30.000
              },
              {
                "EggTypeId": 1,
                "Name": "White",
                "Identifier": "white",
                "JapaneseName": "白",
                "LowerEchelonChance": 60.000,
                "MiddleEchelonChance": 40.000,
                "UpperEchelonChance": 20.000
              }
            ]
            """;

        /// <summary>
        /// Every Monster in the game.
        /// </summary>
        public const string MonsterJsonString = """
                        [
              {
                "MonsterId": 87,
                "FamilyId": 8,
                "RankId": 7,
                "Number": null,
                "Name": "??? Family (A)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "boss-a",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 80,
                "FamilyId": 8,
                "RankId": 10,
                "Number": null,
                "Name": "??? Family (Any)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "boss-any",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 86,
                "FamilyId": 8,
                "RankId": 6,
                "Number": null,
                "Name": "??? Family (B)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "boss-b",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 85,
                "FamilyId": 8,
                "RankId": 5,
                "Number": null,
                "Name": "??? Family (C)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "boss-c",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 84,
                "FamilyId": 8,
                "RankId": 4,
                "Number": null,
                "Name": "??? Family (D)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "boss-d",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 83,
                "FamilyId": 8,
                "RankId": 3,
                "Number": null,
                "Name": "??? Family (E)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "boss-e",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 82,
                "FamilyId": 8,
                "RankId": 2,
                "Number": null,
                "Name": "??? Family (F)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "boss-f",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 81,
                "FamilyId": 8,
                "RankId": 1,
                "Number": null,
                "Name": "??? Family (G)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "boss-g",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 88,
                "FamilyId": 8,
                "RankId": 8,
                "Number": null,
                "Name": "??? Family (S)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "boss-s",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 89,
                "FamilyId": 8,
                "RankId": 9,
                "Number": null,
                "Name": "??? Family (X)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "boss-x",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 466,
                "FamilyId": 5,
                "RankId": 6,
                "Number": 345,
                "Name": "A3G15",
                "JapaneseName": "デュランダル",
                "FrenchName": "A3G15",
                "Identifier": "a3g15",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 4,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1290,
                "MaxMP": 330,
                "MaxAtt": 580,
                "MaxDef": 620,
                "MaxAgi": 530,
                "MaxWis": 570,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 503,
                "FamilyId": 6,
                "RankId": 8,
                "Number": 426,
                "Name": "Aamon",
                "JapaneseName": "エビルプリースト",
                "FrenchName": "Aamon",
                "Identifier": "aamon",
                "HP": 3,
                "MP": 4,
                "Att": 2,
                "Def": 4,
                "Agi": 5,
                "Wis": 5,
                "MaxHP": 1260,
                "MaxMP": 500,
                "MaxAtt": 410,
                "MaxDef": 550,
                "MaxAgi": 610,
                "MaxWis": 770,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 433,
                "FamilyId": 4,
                "RankId": 6,
                "Number": 268,
                "Name": "Abominable Showman",
                "JapaneseName": "ベロリンマン",
                "FrenchName": "Abominhomme des neiges",
                "Identifier": "abominable-showman",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 3,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1330,
                "MaxMP": 300,
                "MaxAtt": 590,
                "MaxDef": 490,
                "MaxAgi": 610,
                "MaxWis": 390,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 443,
                "FamilyId": 5,
                "RankId": 4,
                "Number": 314,
                "Name": "Abracadabrador",
                "JapaneseName": "サブナック",
                "FrenchName": "Abracadabraque",
                "Identifier": "abracadabrador",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1350,
                "MaxMP": 430,
                "MaxAtt": 570,
                "MaxDef": 550,
                "MaxAgi": 370,
                "MaxWis": 640,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 359,
                "FamilyId": 2,
                "RankId": 4,
                "Number": 97,
                "Name": "Abyss Diver",
                "JapaneseName": "ヘルダイバー",
                "FrenchName": "Abyssaure",
                "Identifier": "abyss-diver",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 4,
                "Agi": 3,
                "Wis": 1,
                "MaxHP": 1350,
                "MaxMP": 320,
                "MaxAtt": 580,
                "MaxDef": 630,
                "MaxAgi": 550,
                "MaxWis": 290,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 382,
                "FamilyId": 2,
                "RankId": 8,
                "Number": 130,
                "Name": "Abyssal Dragon",
                "JapaneseName": "ドラゴンアビス",
                "FrenchName": "Dragon des abysses",
                "Identifier": "abyssal-dragon",
                "HP": 4,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1370,
                "MaxMP": 250,
                "MaxAtt": 590,
                "MaxDef": 430,
                "MaxAgi": 500,
                "MaxWis": 560,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 594,
                "FamilyId": 5,
                "RankId": 6,
                "Number": 342,
                "Name": "Admirer",
                "JapaneseName": "ジェリーマン",
                "FrenchName": "Viscaire",
                "Identifier": "admirer",
                "HP": 4,
                "MP": 3,
                "Att": 1,
                "Def": 1,
                "Agi": 4,
                "Wis": 3,
                "MaxHP": 1420,
                "MaxMP": 460,
                "MaxAtt": 380,
                "MaxDef": 330,
                "MaxAgi": 580,
                "MaxWis": 510,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 107,
                "FamilyId": 2,
                "RankId": 1,
                "Number": 68,
                "Name": "Airbagon",
                "JapaneseName": "はじけドーラ",
                "FrenchName": "Méthanosaure",
                "Identifier": "airbagon",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1410,
                "MaxMP": 290,
                "MaxAtt": 590,
                "MaxDef": 670,
                "MaxAgi": 390,
                "MaxWis": 340,
                "Trivia": "Dragons who love giving humans a good fright by inflating themselves and then making themselves burst. In order to get the biggest bang they can, they inhale huge volumes of air but occasionally wimp out before they pop.",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 593,
                "FamilyId": 5,
                "RankId": 6,
                "Number": 341,
                "Name": "Alarmour",
                "JapaneseName": "サタンメイル",
                "FrenchName": "Alarmure",
                "Identifier": "alarmour",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1320,
                "MaxMP": 440,
                "MaxAtt": 580,
                "MaxDef": 670,
                "MaxAgi": 420,
                "MaxWis": 510,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 289,
                "FamilyId": 1,
                "RankId": 3,
                "Number": 22,
                "Name": "Angel Slime",
                "JapaneseName": "エンゼルスライム",
                "FrenchName": "Gluangélique",
                "Identifier": "angel-slime",
                "HP": 2,
                "MP": 4,
                "Att": 1,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1320,
                "MaxMP": 650,
                "MaxAtt": 350,
                "MaxDef": 420,
                "MaxAgi": 590,
                "MaxWis": 670,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 108,
                "FamilyId": 4,
                "RankId": 1,
                "Number": 205,
                "Name": "Antguzzler",
                "JapaneseName": "アントベア",
                "FrenchName": "Gloutofourmilier",
                "Identifier": "antguzzler",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 1,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1380,
                "MaxMP": 450,
                "MaxAtt": 610,
                "MaxDef": 380,
                "MaxAgi": 440,
                "MaxWis": 450,
                "Trivia": "These long-snouted  monsters resemble spiny anteaters. Their lengthy tongues are well-adapted to slurping army ants up from their nests.",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 488,
                "FamilyId": 6,
                "RankId": 6,
                "Number": 405,
                "Name": "Archdemon",
                "JapaneseName": "アークデーモン",
                "FrenchName": "Archidémon",
                "Identifier": "archdemon",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1360,
                "MaxMP": 400,
                "MaxAtt": 580,
                "MaxDef": 530,
                "MaxAgi": 400,
                "MaxWis": 570,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 398,
                "FamilyId": 3,
                "RankId": 5,
                "Number": 182,
                "Name": "Armoured Scorpion",
                "JapaneseName": "さそりアーマー",
                "FrenchName": "Scorpion blindé",
                "Identifier": "armoured-scorpion",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 300,
                "MaxAtt": 620,
                "MaxDef": 670,
                "MaxAgi": 450,
                "MaxWis": 390,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 109,
                "FamilyId": 2,
                "RankId": 2,
                "Number": 73,
                "Name": "Armoured Wartoise",
                "JapaneseName": "アイアンタートル",
                "FrenchName": "Tortumastok",
                "Identifier": "armoured-wartoise",
                "HP": 2,
                "MP": 3,
                "Att": 1,
                "Def": 5,
                "Agi": 1,
                "Wis": 3,
                "MaxHP": 1370,
                "MaxMP": 540,
                "MaxAtt": 410,
                "MaxDef": 800,
                "MaxAgi": 300,
                "MaxWis": 660,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 495,
                "FamilyId": 6,
                "RankId": 7,
                "Number": 415,
                "Name": "Atlas",
                "JapaneseName": "アトラス",
                "FrenchName": "Atlas",
                "Identifier": "atlas",
                "HP": 4,
                "MP": 1,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1440,
                "MaxMP": 290,
                "MaxAtt": 550,
                "MaxDef": 640,
                "MaxAgi": 430,
                "MaxWis": 250,
                "Trivia": null,
                "EggTypeId": 4,
                "Notes": null
              },
              {
                "MonsterId": 601,
                "FamilyId": 2,
                "RankId": 6,
                "Number": 114,
                "Name": "Avarith",
                "JapaneseName": "フールフール",
                "FrenchName": "Avariss",
                "Identifier": "avarith",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1290,
                "MaxMP": 500,
                "MaxAtt": 570,
                "MaxDef": 640,
                "MaxAgi": 390,
                "MaxWis": 680,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 110,
                "FamilyId": 5,
                "RankId": 2,
                "Number": 295,
                "Name": "Avian Android",
                "JapaneseName": "トルトリーナ",
                "FrenchName": "Mécapiaf",
                "Identifier": "avian-android",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 4,
                "Wis": 1,
                "MaxHP": 1310,
                "MaxMP": 470,
                "MaxAtt": 580,
                "MaxDef": 430,
                "MaxAgi": 630,
                "MaxWis": 340,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 111,
                "FamilyId": 3,
                "RankId": 3,
                "Number": 167,
                "Name": "Awebergine",
                "JapaneseName": "メランザーナ",
                "FrenchName": "Supergine",
                "Identifier": "awebergine",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 420,
                "MaxAtt": 560,
                "MaxDef": 400,
                "MaxAgi": 540,
                "MaxWis": 440,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 356,
                "FamilyId": 2,
                "RankId": 4,
                "Number": 91,
                "Name": "Axesaurus",
                "JapaneseName": "アックスドラゴン",
                "FrenchName": "Eskintosaure",
                "Identifier": "axesaurus",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1420,
                "MaxMP": 330,
                "MaxAtt": 560,
                "MaxDef": 620,
                "MaxAgi": 420,
                "MaxWis": 310,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 113,
                "FamilyId": 5,
                "RankId": 1,
                "Number": 289,
                "Name": "Bag o' Laughs",
                "JapaneseName": "わらいぶくろ",
                "FrenchName": "Maransac",
                "Identifier": "bag-o-laughs",
                "HP": 1,
                "MP": 3,
                "Att": 1,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1340,
                "MaxMP": 500,
                "MaxAtt": 460,
                "MaxDef": 470,
                "MaxAgi": 530,
                "MaxWis": 590,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 454,
                "FamilyId": 5,
                "RankId": 5,
                "Number": 327,
                "Name": "Bag o' Sweets",
                "JapaneseName": "スウィートバッグ",
                "FrenchName": "Sacarose",
                "Identifier": "bag-o-sweets",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 4,
                "Wis": 3,
                "MaxHP": 1300,
                "MaxMP": 460,
                "MaxAtt": 490,
                "MaxDef": 430,
                "MaxAgi": 630,
                "MaxWis": 570,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 301,
                "FamilyId": 5,
                "RankId": 4,
                "Number": 321,
                "Name": "Bag o' Tricks",
                "JapaneseName": "ふくぶくろ",
                "FrenchName": "Sacaveine",
                "Identifier": "bag-o-tricks",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1330,
                "MaxMP": 450,
                "MaxAtt": 590,
                "MaxDef": 420,
                "MaxAgi": 510,
                "MaxWis": 510,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 114,
                "FamilyId": 3,
                "RankId": 2,
                "Number": 155,
                "Name": "Bagworm",
                "JapaneseName": "ミノーン",
                "FrenchName": "Sacaver",
                "Identifier": "bagworm",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1340,
                "MaxMP": 480,
                "MaxAtt": 560,
                "MaxDef": 590,
                "MaxAgi": 400,
                "MaxWis": 550,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 407,
                "FamilyId": 3,
                "RankId": 6,
                "Number": 196,
                "Name": "Baleen Mage",
                "JapaneseName": "ホエールマージ",
                "FrenchName": "Sorciétacé",
                "Identifier": "baleen-mage",
                "HP": 4,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1420,
                "MaxMP": 420,
                "MaxAtt": 480,
                "MaxDef": 560,
                "MaxAgi": 350,
                "MaxWis": 580,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 463,
                "FamilyId": 5,
                "RankId": 6,
                "Number": 339,
                "Name": "Balhib",
                "JapaneseName": "ゴールデンゴーレム",
                "FrenchName": "Phix",
                "Identifier": "balhib",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 5,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 280,
                "MaxAtt": 590,
                "MaxDef": 680,
                "MaxAgi": 460,
                "MaxWis": 440,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 614,
                "FamilyId": 6,
                "RankId": 7,
                "Number": 423,
                "Name": "Balzack",
                "JapaneseName": "バルザック",
                "FrenchName": "Dickenz",
                "Identifier": "balzack",
                "HP": 4,
                "MP": 2,
                "Att": 4,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 360,
                "MaxAtt": 660,
                "MaxDef": 530,
                "MaxAgi": 410,
                "MaxWis": 390,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 460,
                "FamilyId": 5,
                "RankId": 6,
                "Number": 336,
                "Name": "Bamboogieman",
                "JapaneseName": "からくりだいみょう",
                "FrenchName": "Bambouligan",
                "Identifier": "bamboogieman",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1360,
                "MaxMP": 370,
                "MaxAtt": 580,
                "MaxDef": 450,
                "MaxAgi": 440,
                "MaxWis": 600,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 115,
                "FamilyId": 5,
                "RankId": 1,
                "Number": 283,
                "Name": "Bambooligan",
                "JapaneseName": "たけやりへい",
                "FrenchName": "Bambougre",
                "Identifier": "bambooligan",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1390,
                "MaxMP": 290,
                "MaxAtt": 580,
                "MaxDef": 500,
                "MaxAgi": 490,
                "MaxWis": 410,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 116,
                "FamilyId": 3,
                "RankId": 1,
                "Number": 136,
                "Name": "Bantamweight",
                "JapaneseName": "おおにわとり",
                "FrenchName": "Poids-coq",
                "Identifier": "bantamweight",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 2,
                "Agi": 4,
                "Wis": 3,
                "MaxHP": 1270,
                "MaxMP": 320,
                "MaxAtt": 540,
                "MaxDef": 440,
                "MaxAgi": 690,
                "MaxWis": 600,
                "Trivia": "These thumping great chickens have learned how to fly. Thanks to their highly-developed flight muscles, they can strike with the power of trained puglist.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 534,
                "FamilyId": 8,
                "RankId": 7,
                "Number": 498,
                "Name": "Baramos",
                "JapaneseName": "バラモス",
                "FrenchName": "Baramos",
                "Identifier": "baramos",
                "HP": 3,
                "MP": 4,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 5,
                "MaxHP": 1360,
                "MaxMP": 570,
                "MaxAtt": 410,
                "MaxDef": 370,
                "MaxAgi": 460,
                "MaxWis": 780,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 383,
                "FamilyId": 2,
                "RankId": 8,
                "Number": 131,
                "Name": "Barbarus",
                "JapaneseName": "闇竜バルボロス",
                "FrenchName": "Barbarus",
                "Identifier": "barbarus",
                "HP": 4,
                "MP": 1,
                "Att": 3,
                "Def": 3,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1350,
                "MaxMP": 280,
                "MaxAtt": 590,
                "MaxDef": 510,
                "MaxAgi": 460,
                "MaxWis": 610,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 634,
                "FamilyId": 6,
                "RankId": 7,
                "Number": 425,
                "Name": "Barbatos",
                "JapaneseName": "ヘルバトラー",
                "FrenchName": "Barbatos",
                "Identifier": "barbatos",
                "HP": 4,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1400,
                "MaxMP": 380,
                "MaxAtt": 600,
                "MaxDef": 360,
                "MaxAgi": 420,
                "MaxWis": 520,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 582,
                "FamilyId": 3,
                "RankId": 3,
                "Number": 164,
                "Name": "Barracuda",
                "JapaneseName": "とつげきうお",
                "FrenchName": "Barracuda",
                "Identifier": "barracuda",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1400,
                "MaxMP": 320,
                "MaxAtt": 610,
                "MaxDef": 440,
                "MaxAgi": 500,
                "MaxWis": 320,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 290,
                "FamilyId": 3,
                "RankId": 3,
                "Number": 165,
                "Name": "Beanie Meanie",
                "JapaneseName": "ビーンファイター",
                "FrenchName": "Combaricot",
                "Identifier": "beanie-meanie",
                "HP": 0,
                "MP": 0,
                "Att": 0,
                "Def": 0,
                "Agi": 0,
                "Wis": 0,
                "MaxHP": 1410,
                "MaxMP": 400,
                "MaxAtt": 530,
                "MaxDef": 330,
                "MaxAgi": 460,
                "MaxWis": 550,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 47,
                "FamilyId": 4,
                "RankId": 7,
                "Number": null,
                "Name": "Beast Family (A)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "beast-a",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 40,
                "FamilyId": 4,
                "RankId": 10,
                "Number": null,
                "Name": "Beast Family (Any)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "beast-any",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 46,
                "FamilyId": 4,
                "RankId": 6,
                "Number": null,
                "Name": "Beast Family (B)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "beast-b",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 45,
                "FamilyId": 4,
                "RankId": 5,
                "Number": null,
                "Name": "Beast Family (C)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "beast-c",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 44,
                "FamilyId": 4,
                "RankId": 4,
                "Number": null,
                "Name": "Beast Family (D)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "beast-d",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 43,
                "FamilyId": 4,
                "RankId": 3,
                "Number": null,
                "Name": "Beast Family (E)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "beast-e",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 42,
                "FamilyId": 4,
                "RankId": 2,
                "Number": null,
                "Name": "Beast Family (F)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "beast-f",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 41,
                "FamilyId": 4,
                "RankId": 1,
                "Number": null,
                "Name": "Beast Family (G)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "beast-g",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 48,
                "FamilyId": 4,
                "RankId": 8,
                "Number": null,
                "Name": "Beast Family (S)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "beast-s",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 49,
                "FamilyId": 4,
                "RankId": 9,
                "Number": null,
                "Name": "Beast Family (X)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "beast-x",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 274,
                "FamilyId": 1,
                "RankId": 3,
                "Number": 30,
                "Name": "Behemoth Slime",
                "JapaneseName": "もりもりスライム",
                "FrenchName": "Gigluant",
                "Identifier": "behemoth-slime",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1380,
                "MaxMP": 440,
                "MaxAtt": 580,
                "MaxDef": 540,
                "MaxAgi": 460,
                "MaxWis": 320,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 117,
                "FamilyId": 6,
                "RankId": 3,
                "Number": 382,
                "Name": "Beleth",
                "JapaneseName": "ベレス",
                "FrenchName": "Byleth",
                "Identifier": "beleth",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1360,
                "MaxMP": 390,
                "MaxAtt": 510,
                "MaxDef": 380,
                "MaxAgi": 550,
                "MaxWis": 570,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 502,
                "FamilyId": 6,
                "RankId": 7,
                "Number": 424,
                "Name": "Belial",
                "JapaneseName": "ベリアル",
                "FrenchName": "Bélial",
                "Identifier": "belial",
                "HP": 3,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1350,
                "MaxMP": 400,
                "MaxAtt": 520,
                "MaxDef": 550,
                "MaxAgi": 430,
                "MaxWis": 650,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 403,
                "FamilyId": 3,
                "RankId": 6,
                "Number": 189,
                "Name": "Belisha Beakon",
                "JapaneseName": "アカイライ",
                "FrenchName": "Rapacepasse",
                "Identifier": "belisha-beakon",
                "HP": 3,
                "MP": 2,
                "Att": 2,
                "Def": 1,
                "Agi": 3,
                "Wis": 5,
                "MaxHP": 1370,
                "MaxMP": 320,
                "MaxAtt": 470,
                "MaxDef": 300,
                "MaxAgi": 540,
                "MaxWis": 780,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 332,
                "FamilyId": 1,
                "RankId": 4,
                "Number": 40,
                "Name": "Beshemoth Slime",
                "JapaneseName": "もりもりベス",
                "FrenchName": "Gigluante",
                "Identifier": "beshemoth-slime",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 3,
                "Agi": 1,
                "Wis": 1,
                "MaxHP": 1460,
                "MaxMP": 460,
                "MaxAtt": 590,
                "MaxDef": 580,
                "MaxAgi": 250,
                "MaxWis": 340,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 595,
                "FamilyId": 6,
                "RankId": 6,
                "Number": 411,
                "Name": "Bilhaw",
                "JapaneseName": "セルゲイナス",
                "FrenchName": "Chiron",
                "Identifier": "bilhaw",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 4,
                "Agi": 4,
                "Wis": 4,
                "MaxHP": 1240,
                "MaxMP": 380,
                "MaxAtt": 470,
                "MaxDef": 640,
                "MaxAgi": 630,
                "MaxWis": 720,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 584,
                "FamilyId": 8,
                "RankId": 8,
                "Number": 502,
                "Name": "Bishop Ladja",
                "JapaneseName": "ゲマ",
                "FrenchName": "Erebos le Fou",
                "Identifier": "bishop-ladja",
                "HP": 4,
                "MP": 4,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 5,
                "MaxHP": 1350,
                "MaxMP": 590,
                "MaxAtt": 470,
                "MaxDef": 380,
                "MaxAgi": 390,
                "MaxWis": 810,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 373,
                "FamilyId": 2,
                "RankId": 6,
                "Number": 115,
                "Name": "Black Dragon",
                "JapaneseName": "ブラックドラゴン",
                "FrenchName": "Dragon noir",
                "Identifier": "black-dragon",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1410,
                "MaxMP": 290,
                "MaxAtt": 580,
                "MaxDef": 470,
                "MaxAgi": 470,
                "MaxWis": 400,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 118,
                "FamilyId": 6,
                "RankId": 1,
                "Number": 358,
                "Name": "Blinkster",
                "JapaneseName": "ベビーマジシャン",
                "FrenchName": "Fée brile",
                "Identifier": "blinkster",
                "HP": 1,
                "MP": 2,
                "Att": 1,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1370,
                "MaxMP": 420,
                "MaxAtt": 430,
                "MaxDef": 570,
                "MaxAgi": 480,
                "MaxWis": 610,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 456,
                "FamilyId": 5,
                "RankId": 5,
                "Number": 330,
                "Name": "Blizzybody",
                "JapaneseName": "ブリザードマン",
                "FrenchName": "Glazon",
                "Identifier": "blizzybody",
                "HP": 3,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 480,
                "MaxAtt": 510,
                "MaxDef": 440,
                "MaxAgi": 500,
                "MaxWis": 480,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 487,
                "FamilyId": 6,
                "RankId": 5,
                "Number": 404,
                "Name": "Bloodbonnet",
                "JapaneseName": "レッドイーター",
                "FrenchName": "Frappe-capuche",
                "Identifier": "assassin-circle",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1300,
                "MaxMP": 350,
                "MaxAtt": 650,
                "MaxDef": 480,
                "MaxAgi": 560,
                "MaxWis": 450,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 511,
                "FamilyId": 7,
                "RankId": 4,
                "Number": 464,
                "Name": "Bloody Hand",
                "JapaneseName": "ブラッドハンド",
                "FrenchName": "Main sanglante",
                "Identifier": "bloody-hand",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1410,
                "MaxMP": 310,
                "MaxAtt": 630,
                "MaxDef": 380,
                "MaxAgi": 440,
                "MaxWis": 430,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 119,
                "FamilyId": 3,
                "RankId": 1,
                "Number": 143,
                "Name": "Bludgerigar",
                "JapaneseName": "ピッキー",
                "FrenchName": "Aratétou",
                "Identifier": "bludgerigar",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 1,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1310,
                "MaxMP": 550,
                "MaxAtt": 590,
                "MaxDef": 340,
                "MaxAgi": 550,
                "MaxWis": 490,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 620,
                "FamilyId": 5,
                "RankId": 5,
                "Number": 329,
                "Name": "Blue Moon",
                "JapaneseName": "なげきムーン",
                "FrenchName": "Mornelune",
                "Identifier": "blue-moon",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1340,
                "MaxMP": 530,
                "MaxAtt": 540,
                "MaxDef": 520,
                "MaxAgi": 390,
                "MaxWis": 630,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 624,
                "FamilyId": 2,
                "RankId": 5,
                "Number": 107,
                "Name": "Bobonga",
                "JapaneseName": "ボボンガー",
                "FrenchName": "Cobonga",
                "Identifier": "bobonga",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1420,
                "MaxMP": 320,
                "MaxAtt": 600,
                "MaxDef": 470,
                "MaxAgi": 440,
                "MaxWis": 350,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 120,
                "FamilyId": 6,
                "RankId": 1,
                "Number": 362,
                "Name": "Bodkin Archer",
                "JapaneseName": "リリパット",
                "FrenchName": "Archer vert",
                "Identifier": "bodkin-archer",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1410,
                "MaxMP": 460,
                "MaxAtt": 520,
                "MaxDef": 500,
                "MaxAgi": 460,
                "MaxWis": 340,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 295,
                "FamilyId": 6,
                "RankId": 3,
                "Number": 380,
                "Name": "Bodkin Fletcher",
                "JapaneseName": "どくやずきん",
                "FrenchName": "Dardeur",
                "Identifier": "bodkin-fletcher",
                "HP": 1,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1300,
                "MaxMP": 400,
                "MaxAtt": 610,
                "MaxDef": 440,
                "MaxAgi": 550,
                "MaxWis": 540,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 458,
                "FamilyId": 5,
                "RankId": 5,
                "Number": 334,
                "Name": "Bomboulder",
                "JapaneseName": "メガザルロック",
                "FrenchName": "Vulcanobombe",
                "Identifier": "bomboulder",
                "HP": 3,
                "MP": 3,
                "Att": 2,
                "Def": 4,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1390,
                "MaxMP": 460,
                "MaxAtt": 440,
                "MaxDef": 640,
                "MaxAgi": 400,
                "MaxWis": 560,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 523,
                "FamilyId": 7,
                "RankId": 6,
                "Number": 481,
                "Name": "Bone Baron",
                "JapaneseName": "しにがみきぞく",
                "FrenchName": "Baron d'os",
                "Identifier": "bone-baron",
                "HP": 3,
                "MP": 2,
                "Att": 2,
                "Def": 3,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1340,
                "MaxMP": 390,
                "MaxAtt": 530,
                "MaxDef": 530,
                "MaxAgi": 510,
                "MaxWis": 540,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 514,
                "FamilyId": 7,
                "RankId": 4,
                "Number": 467,
                "Name": "Bone Idol",
                "JapaneseName": "ほねリーダー",
                "FrenchName": "Tue-tête",
                "Identifier": "bone-idol",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1280,
                "MaxMP": 520,
                "MaxAtt": 520,
                "MaxDef": 440,
                "MaxAgi": 570,
                "MaxWis": 640,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 532,
                "FamilyId": 7,
                "RankId": 8,
                "Number": 496,
                "Name": "Bones of Baramos",
                "JapaneseName": "バラモスゾンビ",
                "FrenchName": "Os de Baramos",
                "Identifier": "bones-of-baramos",
                "HP": 5,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 1,
                "MaxHP": 1450,
                "MaxMP": 320,
                "MaxAtt": 560,
                "MaxDef": 390,
                "MaxAgi": 480,
                "MaxWis": 310,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 121,
                "FamilyId": 5,
                "RankId": 2,
                "Number": 294,
                "Name": "Bongo Drongo",
                "JapaneseName": "ドラムゴート",
                "FrenchName": "Dingo bongo",
                "Identifier": "bongo-drongo",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1380,
                "MaxMP": 460,
                "MaxAtt": 600,
                "MaxDef": 450,
                "MaxAgi": 410,
                "MaxWis": 450,
                "Trivia": "Sturdy spirits in the thrall of their large-faced bongos. All manner of monsters are drawn in by their deft drumming, entranced by the intricate rhapsody of rhythm.",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 625,
                "FamilyId": 5,
                "RankId": 5,
                "Number": 332,
                "Name": "Bongo Fandango",
                "JapaneseName": "ホワイトビート",
                "FrenchName": "Big bongo",
                "Identifier": "bongo-fandango",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 510,
                "MaxAtt": 590,
                "MaxDef": 500,
                "MaxAgi": 420,
                "MaxWis": 390,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 122,
                "FamilyId": 4,
                "RankId": 2,
                "Number": 225,
                "Name": "Boppin' Badger",
                "JapaneseName": "ポンポコだぬき",
                "FrenchName": "Blaireau bongo",
                "Identifier": "boppin-badger",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 310,
                "MaxAtt": 580,
                "MaxDef": 590,
                "MaxAgi": 510,
                "MaxWis": 420,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 579,
                "FamilyId": 2,
                "RankId": 4,
                "Number": 93,
                "Name": "Boreal Serpent",
                "JapaneseName": "スノードラゴン",
                "FrenchName": "Serpolaire",
                "Identifier": "boreal-serpent",
                "HP": 2,
                "MP": 1,
                "Att": 2,
                "Def": 4,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1330,
                "MaxMP": 290,
                "MaxAtt": 520,
                "MaxDef": 600,
                "MaxAgi": 490,
                "MaxWis": 670,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 476,
                "FamilyId": 6,
                "RankId": 4,
                "Number": 390,
                "Name": "Boss Troll",
                "JapaneseName": "ボストロール",
                "FrenchName": "Chef troll",
                "Identifier": "boss-troll",
                "HP": 3,
                "MP": 1,
                "Att": 4,
                "Def": 4,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1400,
                "MaxMP": 300,
                "MaxAtt": 670,
                "MaxDef": 640,
                "MaxAgi": 390,
                "MaxWis": 240,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 123,
                "FamilyId": 1,
                "RankId": 2,
                "Number": 20,
                "Name": "Box Slime",
                "JapaneseName": "ボックススライム",
                "FrenchName": "Gluanbloc",
                "Identifier": "box-slime",
                "HP": 2,
                "MP": 4,
                "Att": 1,
                "Def": 4,
                "Agi": 1,
                "Wis": 3,
                "MaxHP": 1370,
                "MaxMP": 600,
                "MaxAtt": 470,
                "MaxDef": 670,
                "MaxAgi": 280,
                "MaxWis": 650,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 390,
                "FamilyId": 3,
                "RankId": 4,
                "Number": 173,
                "Name": "Brimstone Bulb",
                "JapaneseName": "じごくのたまねぎ",
                "FrenchName": "Monstropoiro",
                "Identifier": "brimstone-bulb",
                "HP": 3,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1400,
                "MaxMP": 410,
                "MaxAtt": 470,
                "MaxDef": 410,
                "MaxAgi": 540,
                "MaxWis": 460,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 124,
                "FamilyId": 2,
                "RankId": 2,
                "Number": 76,
                "Name": "Briny Bronco",
                "JapaneseName": "シーホース",
                "FrenchName": "Mustang de mer",
                "Identifier": "briny-bronco",
                "HP": 1,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1330,
                "MaxMP": 360,
                "MaxAtt": 630,
                "MaxDef": 470,
                "MaxAgi": 510,
                "MaxWis": 470,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 308,
                "FamilyId": 5,
                "RankId": 3,
                "Number": 305,
                "Name": "Brollygagger",
                "JapaneseName": "キラーアンブレラ",
                "FrenchName": "Hécatombrelle",
                "Identifier": "brollygagger",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1360,
                "MaxMP": 360,
                "MaxAtt": 560,
                "MaxDef": 480,
                "MaxAgi": 460,
                "MaxWis": 580,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 307,
                "FamilyId": 4,
                "RankId": 3,
                "Number": 236,
                "Name": "Brownie",
                "JapaneseName": "ブラウニー",
                "FrenchName": "Martebrun",
                "Identifier": "brownie",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 320,
                "MaxAtt": 650,
                "MaxDef": 550,
                "MaxAgi": 490,
                "MaxWis": 390,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 103,
                "FamilyId": 1,
                "RankId": 1,
                "Number": 7,
                "Name": "Bubble Slime",
                "JapaneseName": "バブルスライム",
                "FrenchName": "Gluanbulle",
                "Identifier": "bubble-slime",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1400,
                "MaxMP": 620,
                "MaxAtt": 500,
                "MaxDef": 490,
                "MaxAgi": 420,
                "MaxWis": 350,
                "Trivia": "These unfortunate creatures were once normal slimes until permeated by swamp poison, causing their bodies to collapse like underbaked meringue.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 126,
                "FamilyId": 1,
                "RankId": 1,
                "Number": 4,
                "Name": "Buddy Slime",
                "JapaneseName": "スライムツリー",
                "FrenchName": "Tuberglule",
                "Identifier": "buddy-slime",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 1,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1340,
                "MaxMP": 540,
                "MaxAtt": 550,
                "MaxDef": 240,
                "MaxAgi": 490,
                "MaxWis": 680,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 432,
                "FamilyId": 4,
                "RankId": 6,
                "Number": 267,
                "Name": "Buffalogre",
                "JapaneseName": "バッファロン",
                "FrenchName": "Encorneur",
                "Identifier": "buffalogre",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 4,
                "Agi": 3,
                "Wis": 1,
                "MaxHP": 1400,
                "MaxMP": 290,
                "MaxAtt": 570,
                "MaxDef": 640,
                "MaxAgi": 480,
                "MaxWis": 270,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 127,
                "FamilyId": 3,
                "RankId": 2,
                "Number": 146,
                "Name": "Bullfinch",
                "JapaneseName": "あばれうしどり",
                "FrenchName": "Taurapace",
                "Identifier": "bullfinch",
                "HP": 1,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1320,
                "MaxMP": 390,
                "MaxAtt": 620,
                "MaxDef": 527,
                "MaxAgi": 493,
                "MaxWis": 480,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 128,
                "FamilyId": 4,
                "RankId": 1,
                "Number": 207,
                "Name": "Bunicorn",
                "JapaneseName": "いっかくうさぎ",
                "FrenchName": "Lapicorne",
                "Identifier": "bunicorn",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 350,
                "MaxAtt": 570,
                "MaxDef": 430,
                "MaxAgi": 540,
                "MaxWis": 420,
                "Trivia": "These creatures might resemble rabbits, but meet one of their horns head-on and you'll understand the difference rather sharpish. They pass the long nights huddled together in their warrens.",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 461,
                "FamilyId": 5,
                "RankId": 6,
                "Number": 337,
                "Name": "Buntzenberner",
                "JapaneseName": "ギャスモン",
                "FrenchName": "Brûle-pourprin",
                "Identifier": "buntzenberner",
                "HP": 3,
                "MP": 3,
                "Att": 2,
                "Def": 1,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1400,
                "MaxMP": 490,
                "MaxAtt": 470,
                "MaxDef": 300,
                "MaxAgi": 420,
                "MaxWis": 730,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 129,
                "FamilyId": 3,
                "RankId": 2,
                "Number": 151,
                "Name": "Cactiball",
                "JapaneseName": "サボテンボール",
                "FrenchName": "Cactueur",
                "Identifier": "cactiball",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 310,
                "MaxAtt": 630,
                "MaxDef": 490,
                "MaxAgi": 460,
                "MaxWis": 440,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 537,
                "FamilyId": 8,
                "RankId": 8,
                "Number": 504,
                "Name": "Calasmos",
                "JapaneseName": "邪神ニズゼルファ",
                "FrenchName": "Kalasmos",
                "Identifier": "khalasmos",
                "HP": 3,
                "MP": 2,
                "Att": 5,
                "Def": 4,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1290,
                "MaxMP": 330,
                "MaxAtt": 740,
                "MaxDef": 550,
                "MaxAgi": 380,
                "MaxWis": 620,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 419,
                "FamilyId": 4,
                "RankId": 4,
                "Number": 246,
                "Name": "Calypso King",
                "JapaneseName": "トロピカキング",
                "FrenchName": "Troubalourd",
                "Identifier": "calypso-king",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1360,
                "MaxMP": 470,
                "MaxAtt": 630,
                "MaxDef": 610,
                "MaxAgi": 410,
                "MaxWis": 300,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 130,
                "FamilyId": 4,
                "RankId": 1,
                "Number": 211,
                "Name": "Candy Cat",
                "JapaneseName": "しましまキャット",
                "FrenchName": "Languochat",
                "Identifier": "candy-cat",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 480,
                "MaxAtt": 560,
                "MaxDef": 510,
                "MaxAgi": 450,
                "MaxWis": 490,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 131,
                "FamilyId": 5,
                "RankId": 2,
                "Number": 298,
                "Name": "Cannibox",
                "JapaneseName": "ひとくいばこ",
                "FrenchName": "Canniboîte",
                "Identifier": "cannibox",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 280,
                "MaxAtt": 630,
                "MaxDef": 590,
                "MaxAgi": 450,
                "MaxWis": 390,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 132,
                "FamilyId": 6,
                "RankId": 2,
                "Number": 373,
                "Name": "Cannonbrawler",
                "JapaneseName": "ランドセーラー",
                "FrenchName": "Cannoniais",
                "Identifier": "cannonbrawler",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1360,
                "MaxMP": 430,
                "MaxAtt": 690,
                "MaxDef": 380,
                "MaxAgi": 460,
                "MaxWis": 350,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 133,
                "FamilyId": 3,
                "RankId": 1,
                "Number": 139,
                "Name": "Capsichum",
                "JapaneseName": "くしざしツインズ",
                "FrenchName": "Piperaduo",
                "Identifier": "capsichum",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 440,
                "MaxAtt": 560,
                "MaxDef": 480,
                "MaxAgi": 480,
                "MaxWis": 460,
                "Trivia": "These terrible twins are in fact born already skewered. Always butting heads, they are often witnessed mid-argument.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 394,
                "FamilyId": 3,
                "RankId": 4,
                "Number": 177,
                "Name": "Carnivine",
                "JapaneseName": "ひとくいそう",
                "FrenchName": "Morchidée",
                "Identifier": "carnivine",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1370,
                "MaxMP": 340,
                "MaxAtt": 590,
                "MaxDef": 430,
                "MaxAgi": 470,
                "MaxWis": 530,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 276,
                "FamilyId": 2,
                "RankId": 3,
                "Number": 86,
                "Name": "Cauldragon",
                "JapaneseName": "毒つぼドラゴン",
                "FrenchName": "Marmitosaure",
                "Identifier": "cauldragon",
                "HP": 2,
                "MP": 2,
                "Att": 4,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 340,
                "MaxAtt": 690,
                "MaxDef": 370,
                "MaxAgi": 460,
                "MaxWis": 410,
                "Trivia": "",
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 530,
                "FamilyId": 7,
                "RankId": 7,
                "Number": 494,
                "Name": "Cetacean Sorcerer",
                "JapaneseName": "ホエールロード",
                "FrenchName": "Orcus-pocus",
                "Identifier": "cetacean-sorcerer",
                "HP": 4,
                "MP": 5,
                "Att": 1,
                "Def": 2,
                "Agi": 2,
                "Wis": 5,
                "MaxHP": 1380,
                "MaxMP": 740,
                "MaxAtt": 360,
                "MaxDef": 320,
                "MaxAgi": 400,
                "MaxWis": 800,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 420,
                "FamilyId": 4,
                "RankId": 4,
                "Number": 247,
                "Name": "Cheater Cheetah",
                "JapaneseName": "ベンガル",
                "FrenchName": "Tigrrr",
                "Identifier": "cheater-cheetah",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1380,
                "MaxMP": 300,
                "MaxAtt": 580,
                "MaxDef": 430,
                "MaxAgi": 480,
                "MaxWis": 530,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 567,
                "FamilyId": 2,
                "RankId": 5,
                "Number": 100,
                "Name": "Chihuawyrm",
                "JapaneseName": "ウルフドラゴン",
                "FrenchName": "Dracorniaud",
                "Identifier": "chihuawyrm",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 4,
                "Wis": 1,
                "MaxHP": 1360,
                "MaxMP": 310,
                "MaxAtt": 600,
                "MaxDef": 430,
                "MaxAgi": 600,
                "MaxWis": 320,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 134,
                "FamilyId": 3,
                "RankId": 3,
                "Number": 158,
                "Name": "Chimaera",
                "JapaneseName": "キメラ",
                "FrenchName": "Chimère",
                "Identifier": "chimaera",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1320,
                "MaxMP": 430,
                "MaxAtt": 570,
                "MaxDef": 500,
                "MaxAgi": 500,
                "MaxWis": 550,
                "Trivia": "",
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 135,
                "FamilyId": 5,
                "RankId": 2,
                "Number": 292,
                "Name": "Chocolate Golem",
                "JapaneseName": "チョコゴーレム",
                "FrenchName": "Golem de chocolat",
                "Identifier": "chocolate-golem",
                "HP": 2,
                "MP": 1,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1410,
                "MaxMP": 310,
                "MaxAtt": 550,
                "MaxDef": 630,
                "MaxAgi": 440,
                "MaxWis": 340,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 293,
                "FamilyId": 7,
                "RankId": 3,
                "Number": 452,
                "Name": "Chocolate Whisp",
                "JapaneseName": "チョコホイップ",
                "FrenchName": "Caboss",
                "Identifier": "chocolate-whisp",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 1,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1350,
                "MaxMP": 540,
                "MaxAtt": 490,
                "MaxDef": 350,
                "MaxAgi": 510,
                "MaxWis": 610,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 376,
                "FamilyId": 2,
                "RankId": 7,
                "Number": 121,
                "Name": "Clawvus",
                "JapaneseName": "クームヤーガ",
                "FrenchName": "Dracorneille",
                "Identifier": "clawvus",
                "HP": 4,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1380,
                "MaxMP": 430,
                "MaxAtt": 550,
                "MaxDef": 390,
                "MaxAgi": 560,
                "MaxWis": 340,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 592,
                "FamilyId": 3,
                "RankId": 6,
                "Number": 190,
                "Name": "Clobster",
                "JapaneseName": "荒野シュリンプ",
                "FrenchName": "Gombaroudeur",
                "Identifier": "clobster",
                "HP": 3,
                "MP": 3,
                "Att": 2,
                "Def": 5,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1400,
                "MaxMP": 430,
                "MaxAtt": 530,
                "MaxDef": 680,
                "MaxAgi": 380,
                "MaxWis": 370,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 136,
                "FamilyId": 5,
                "RankId": 3,
                "Number": 304,
                "Name": "Clockwork Cuckoo",
                "JapaneseName": "ガチャコッコ",
                "FrenchName": "Coucou mécanique",
                "Identifier": "clockwork-cuckoo",
                "HP": 2,
                "MP": 1,
                "Att": 2,
                "Def": 4,
                "Agi": 3,
                "Wis": 1,
                "MaxHP": 1380,
                "MaxMP": 320,
                "MaxAtt": 530,
                "MaxDef": 660,
                "MaxAgi": 520,
                "MaxWis": 300,
                "Trivia": "",
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 137,
                "FamilyId": 6,
                "RankId": 2,
                "Number": 364,
                "Name": "Cloud Surfer",
                "JapaneseName": "くものきょじん",
                "FrenchName": "Nébulogénie",
                "Identifier": "cloud-surfer",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1390,
                "MaxMP": 400,
                "MaxAtt": 560,
                "MaxDef": 470,
                "MaxAgi": 460,
                "MaxWis": 430,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 329,
                "FamilyId": 1,
                "RankId": 4,
                "Number": 36,
                "Name": "Cococoa Blobelisk",
                "JapaneseName": "チョコタワー",
                "FrenchName": "Chocobélisque",
                "Identifier": "cococoa-blobelisk",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 480,
                "MaxAtt": 470,
                "MaxDef": 360,
                "MaxAgi": 600,
                "MaxWis": 480,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 444,
                "FamilyId": 5,
                "RankId": 4,
                "Number": 315,
                "Name": "Coralossus",
                "JapaneseName": "シーゴーレム",
                "FrenchName": "Corosse",
                "Identifier": "coralossus",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1380,
                "MaxMP": 380,
                "MaxAtt": 630,
                "MaxDef": 590,
                "MaxAgi": 380,
                "MaxWis": 390,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 512,
                "FamilyId": 7,
                "RankId": 4,
                "Number": 465,
                "Name": "Corpsickle",
                "JapaneseName": "ポイズンゾンビ",
                "FrenchName": "Outretombe",
                "Identifier": "corpsickle",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1440,
                "MaxMP": 330,
                "MaxAtt": 590,
                "MaxDef": 400,
                "MaxAgi": 430,
                "MaxWis": 370,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 540,
                "FamilyId": 8,
                "RankId": 8,
                "Number": 507,
                "Name": "Corvus",
                "JapaneseName": "堕天使エルギオス",
                "FrenchName": "Corvus",
                "Identifier": "corvus",
                "HP": 4,
                "MP": 2,
                "Att": 4,
                "Def": 3,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1330,
                "MaxMP": 340,
                "MaxAtt": 680,
                "MaxDef": 470,
                "MaxAgi": 390,
                "MaxWis": 630,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 404,
                "FamilyId": 3,
                "RankId": 6,
                "Number": 191,
                "Name": "Cosmic Chimaera",
                "JapaneseName": "スターキメラ",
                "FrenchName": "Chimère cosmique",
                "Identifier": "cosmic-chimaera",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 4,
                "Wis": 3,
                "MaxHP": 1310,
                "MaxMP": 450,
                "MaxAtt": 570,
                "MaxDef": 430,
                "MaxAgi": 560,
                "MaxWis": 520,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 570,
                "FamilyId": 3,
                "RankId": 5,
                "Number": 183,
                "Name": "Crabber Dabber Doo",
                "JapaneseName": "じごくのハサミ",
                "FrenchName": "Crabject",
                "Identifier": "crabber-dabber-doo",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 5,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1320,
                "MaxMP": 340,
                "MaxAtt": 540,
                "MaxDef": 790,
                "MaxAgi": 430,
                "MaxWis": 550,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 306,
                "FamilyId": 3,
                "RankId": 3,
                "Number": 160,
                "Name": "Crabid",
                "JapaneseName": "ぐんたいガニ",
                "FrenchName": "Crabarbare",
                "Identifier": "crabid",
                "HP": 2,
                "MP": 1,
                "Att": 2,
                "Def": 4,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1330,
                "MaxMP": 300,
                "MaxAtt": 570,
                "MaxDef": 720,
                "MaxAgi": 520,
                "MaxWis": 380,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 336,
                "FamilyId": 1,
                "RankId": 5,
                "Number": 45,
                "Name": "Crème Caraslime",
                "JapaneseName": "スライムプディング",
                "FrenchName": "Gluantilly",
                "Identifier": "creme-caraslime",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 1,
                "Wis": 2,
                "MaxHP": 1440,
                "MaxMP": 460,
                "MaxAtt": 630,
                "MaxDef": 410,
                "MaxAgi": 290,
                "MaxWis": 430,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 138,
                "FamilyId": 2,
                "RankId": 2,
                "Number": 75,
                "Name": "Croc-a-Bugle-Doo",
                "JapaneseName": "クロコマーチ",
                "FrenchName": "Jazzligator",
                "Identifier": "croc-a-bugle-doo",
                "HP": 2,
                "MP": 4,
                "Att": 2,
                "Def": 1,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1390,
                "MaxMP": 610,
                "MaxAtt": 580,
                "MaxDef": 270,
                "MaxAgi": 460,
                "MaxWis": 380,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 278,
                "FamilyId": 4,
                "RankId": 3,
                "Number": 235,
                "Name": "Cross Eye",
                "JapaneseName": "ビックアイ",
                "FrenchName": "Nakunœil",
                "Identifier": "cross-eye",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 3,
                "Agi": 1,
                "Wis": 2,
                "MaxHP": 1380,
                "MaxMP": 490,
                "MaxAtt": 620,
                "MaxDef": 540,
                "MaxAgi": 300,
                "MaxWis": 510,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 365,
                "FamilyId": 2,
                "RankId": 5,
                "Number": 104,
                "Name": "Crowgre",
                "JapaneseName": "シャンタク",
                "FrenchName": "Dracorvidé",
                "Identifier": "crowgre",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1350,
                "MaxMP": 340,
                "MaxAtt": 580,
                "MaxDef": 380,
                "MaxAgi": 550,
                "MaxWis": 520,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 139,
                "FamilyId": 3,
                "RankId": 1,
                "Number": 140,
                "Name": "Cruelcumber",
                "JapaneseName": "ズッキーニャ",
                "FrenchName": "Concombrageur",
                "Identifier": "cruelcumber",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1320,
                "MaxMP": 460,
                "MaxAtt": 570,
                "MaxDef": 560,
                "MaxAgi": 490,
                "MaxWis": 480,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 140,
                "FamilyId": 5,
                "RankId": 1,
                "Number": 280,
                "Name": "Cumaulus",
                "JapaneseName": "ギズモ",
                "FrenchName": "Flammulus",
                "Identifier": "cumaulus",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 1,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1340,
                "MaxMP": 430,
                "MaxAtt": 570,
                "MaxDef": 350,
                "MaxAgi": 510,
                "MaxWis": 600,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 331,
                "FamilyId": 1,
                "RankId": 4,
                "Number": 39,
                "Name": "Cureslime",
                "JapaneseName": "ベホマスライム",
                "FrenchName": "Guérigluant",
                "Identifier": "cureslime",
                "HP": 3,
                "MP": 4,
                "Att": 1,
                "Def": 2,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1370,
                "MaxMP": 610,
                "MaxAtt": 360,
                "MaxDef": 370,
                "MaxAgi": 530,
                "MaxWis": 660,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 509,
                "FamilyId": 7,
                "RankId": 4,
                "Number": 461,
                "Name": "Cursed Crooner",
                "JapaneseName": "タタリ御前",
                "FrenchName": "Ténori",
                "Identifier": "cursed-crooner",
                "HP": 1,
                "MP": 3,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1250,
                "MaxMP": 520,
                "MaxAtt": 630,
                "MaxDef": 620,
                "MaxAgi": 420,
                "MaxWis": 660,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 337,
                "FamilyId": 1,
                "RankId": 5,
                "Number": 46,
                "Name": "Cyber Slime",
                "JapaneseName": "スライムボーグ",
                "FrenchName": "Cybergluant",
                "Identifier": "cyber-slime",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1360,
                "MaxMP": 340,
                "MaxAtt": 590,
                "MaxDef": 530,
                "MaxAgi": 420,
                "MaxWis": 570,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 314,
                "FamilyId": 6,
                "RankId": 3,
                "Number": 376,
                "Name": "Cyclops",
                "JapaneseName": "サイクロプス",
                "FrenchName": "Cyclope",
                "Identifier": "cyclops",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1430,
                "MaxMP": 310,
                "MaxAtt": 650,
                "MaxDef": 510,
                "MaxAgi": 380,
                "MaxWis": 300,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 141,
                "FamilyId": 3,
                "RankId": 2,
                "Number": 148,
                "Name": "Cyclown",
                "JapaneseName": "かまいたち",
                "FrenchName": "Cyclown",
                "Identifier": "cyclown",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1310,
                "MaxMP": 570,
                "MaxAtt": 590,
                "MaxDef": 480,
                "MaxAgi": 500,
                "MaxWis": 430,
                "Trivia": "These wicked wing spirits sport their whirlwinds like work attire. Their greatest desire is to welcome wanders into their whirling worlds.",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 142,
                "FamilyId": 2,
                "RankId": 1,
                "Number": 70,
                "Name": "Damselfly",
                "JapaneseName": "フェアリードラゴン",
                "FrenchName": "Damoisel",
                "Identifier": "damselfly",
                "HP": 1,
                "MP": 2,
                "Att": 1,
                "Def": 1,
                "Agi": 5,
                "Wis": 2,
                "MaxHP": 1310,
                "MaxMP": 430,
                "MaxAtt": 460,
                "MaxDef": 210,
                "MaxAgi": 800,
                "MaxWis": 500,
                "Trivia": "These dragons  like to ensorcell travellers with their beautiful fairy wings. Not only bewitching to behold, their wings release a fine powder which puts their prey in a trance.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 143,
                "FamilyId": 6,
                "RankId": 2,
                "Number": 370,
                "Name": "Dancing Devil",
                "JapaneseName": "びっくりサタン",
                "FrenchName": "Diable dansant",
                "Identifier": "dancing-devil",
                "HP": 1,
                "MP": 3,
                "Att": 1,
                "Def": 3,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1350,
                "MaxMP": 460,
                "MaxAtt": 410,
                "MaxDef": 560,
                "MaxAgi": 540,
                "MaxWis": 580,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 451,
                "FamilyId": 5,
                "RankId": 4,
                "Number": 323,
                "Name": "Dancing Flame",
                "JapaneseName": "フレイム",
                "FrenchName": "Brûleflamme",
                "Identifier": "dancing-flame",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1330,
                "MaxMP": 410,
                "MaxAtt": 560,
                "MaxDef": 550,
                "MaxAgi": 500,
                "MaxWis": 500,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 387,
                "FamilyId": 3,
                "RankId": 4,
                "Number": 170,
                "Name": "Dangler Fish",
                "JapaneseName": "エビルアングラー",
                "FrenchName": "Charpirana",
                "Identifier": "dangler-fish",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1320,
                "MaxMP": 410,
                "MaxAtt": 540,
                "MaxDef": 490,
                "MaxAgi": 510,
                "MaxWis": 620,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 428,
                "FamilyId": 4,
                "RankId": 5,
                "Number": 257,
                "Name": "Dark Hare",
                "JapaneseName": "ブラバニクイーン",
                "FrenchName": "Lièvrecorne noir",
                "Identifier": "dark-hare",
                "HP": 2,
                "MP": 2,
                "Att": 4,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1300,
                "MaxMP": 330,
                "MaxAtt": 710,
                "MaxDef": 360,
                "MaxAgi": 570,
                "MaxWis": 450,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 328,
                "FamilyId": 1,
                "RankId": 4,
                "Number": 35,
                "Name": "Dark King Slime",
                "JapaneseName": "ダークキング",
                "FrenchName": "Roi vampigluant",
                "Identifier": "dark-king-slime",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1270,
                "MaxMP": 460,
                "MaxAtt": 560,
                "MaxDef": 430,
                "MaxAgi": 530,
                "MaxWis": 750,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 431,
                "FamilyId": 4,
                "RankId": 6,
                "Number": 262,
                "Name": "Dark Sabrecat",
                "JapaneseName": "シャドウパンサー",
                "FrenchName": "Smilodon noir",
                "Identifier": "dark-sabrecat",
                "HP": 3,
                "MP": 1,
                "Att": 4,
                "Def": 2,
                "Agi": 4,
                "Wis": 1,
                "MaxHP": 1340,
                "MaxMP": 310,
                "MaxAtt": 670,
                "MaxDef": 390,
                "MaxAgi": 580,
                "MaxWis": 340,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 144,
                "FamilyId": 4,
                "RankId": 3,
                "Number": 231,
                "Name": "Dark Sabrecub",
                "JapaneseName": "シャドウベビー",
                "FrenchName": "Smilodon de lait noir",
                "Identifier": "dark-sabrecub",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 330,
                "MaxAtt": 610,
                "MaxDef": 390,
                "MaxAgi": 610,
                "MaxWis": 380,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 145,
                "FamilyId": 1,
                "RankId": 3,
                "Number": 27,
                "Name": "Dark Slime",
                "JapaneseName": "ダークスライム",
                "FrenchName": "Vampigluant",
                "Identifier": "dark-slime",
                "HP": 2,
                "MP": 4,
                "Att": 1,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1340,
                "MaxMP": 590,
                "MaxAtt": 400,
                "MaxDef": 420,
                "MaxAgi": 530,
                "MaxWis": 670,
                "Trivia": "",
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 146,
                "FamilyId": 7,
                "RankId": 3,
                "Number": 449,
                "Name": "Dead Resident",
                "JapaneseName": "しのどれい",
                "FrenchName": "Zombinator",
                "Identifier": "dead-resident",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1380,
                "MaxMP": 320,
                "MaxAtt": 600,
                "MaxDef": 410,
                "MaxAgi": 530,
                "MaxWis": 390,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 67,
                "FamilyId": 6,
                "RankId": 7,
                "Number": null,
                "Name": "Demon Family (A)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "demon-a",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 60,
                "FamilyId": 6,
                "RankId": 10,
                "Number": null,
                "Name": "Demon Family (Any)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "demon-any",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 66,
                "FamilyId": 6,
                "RankId": 6,
                "Number": null,
                "Name": "Demon Family (B)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "demon-b",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 65,
                "FamilyId": 6,
                "RankId": 5,
                "Number": null,
                "Name": "Demon Family (C)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "demon-c",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 64,
                "FamilyId": 6,
                "RankId": 4,
                "Number": null,
                "Name": "Demon Family (D)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "demon-d",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 63,
                "FamilyId": 6,
                "RankId": 3,
                "Number": null,
                "Name": "Demon Family (E)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "demon-e",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 62,
                "FamilyId": 6,
                "RankId": 2,
                "Number": null,
                "Name": "Demon Family (F)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "demon-f",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 61,
                "FamilyId": 6,
                "RankId": 1,
                "Number": null,
                "Name": "Demon Family (G)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "demon-g",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 68,
                "FamilyId": 6,
                "RankId": 8,
                "Number": null,
                "Name": "Demon Family (S)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "demon-s",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 69,
                "FamilyId": 6,
                "RankId": 9,
                "Number": null,
                "Name": "Demon Family (X)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "demon-x",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 527,
                "FamilyId": 7,
                "RankId": 6,
                "Number": 489,
                "Name": "Demon-at-arms",
                "JapaneseName": "まおうのつかい",
                "FrenchName": "Shivattak",
                "Identifier": "demon-at-arms",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1320,
                "MaxMP": 370,
                "MaxAtt": 600,
                "MaxDef": 480,
                "MaxAgi": 410,
                "MaxWis": 750,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 147,
                "FamilyId": 6,
                "RankId": 2,
                "Number": 369,
                "Name": "Dessert Demon",
                "JapaneseName": "デザートデーモン",
                "FrenchName": "Démon du dessert",
                "Identifier": "dessert-demon",
                "HP": 2,
                "MP": 1,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 350,
                "MaxAtt": 590,
                "MaxDef": 500,
                "MaxAgi": 460,
                "MaxWis": 510,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 587,
                "FamilyId": 8,
                "RankId": 8,
                "Number": 510,
                "Name": "Dhoulmagus",
                "JapaneseName": "ドルマゲス",
                "FrenchName": "Dhoulmagus",
                "Identifier": "dhoulmagus",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 3,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1300,
                "MaxMP": 450,
                "MaxAtt": 550,
                "MaxDef": 530,
                "MaxAgi": 470,
                "MaxWis": 680,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 342,
                "FamilyId": 1,
                "RankId": 6,
                "Number": 52,
                "Name": "Diamond Slime",
                "JapaneseName": "クリスタルスライム",
                "FrenchName": "Gluant de diamant",
                "Identifier": "diamond-slime",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 5,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1300,
                "MaxMP": 500,
                "MaxAtt": 500,
                "MaxDef": 740,
                "MaxAgi": 380,
                "MaxWis": 700,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 515,
                "FamilyId": 7,
                "RankId": 4,
                "Number": 468,
                "Name": "Discombombulator",
                "JapaneseName": "ポムポムボム",
                "FrenchName": "Boumbone",
                "Identifier": "discombombulator",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1350,
                "MaxMP": 420,
                "MaxAtt": 580,
                "MaxDef": 460,
                "MaxAgi": 470,
                "MaxWis": 520,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 148,
                "FamilyId": 5,
                "RankId": 2,
                "Number": 293,
                "Name": "Disfigurine",
                "JapaneseName": "とげジョボー",
                "FrenchName": "Défigurine",
                "Identifier": "disfigurine",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 370,
                "MaxAtt": 600,
                "MaxDef": 470,
                "MaxAgi": 510,
                "MaxWis": 480,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 599,
                "FamilyId": 4,
                "RankId": 6,
                "Number": 266,
                "Name": "Don Mole",
                "JapaneseName": "ドンモグーラ",
                "FrenchName": "Mister Taupe",
                "Identifier": "don-mole",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1360,
                "MaxMP": 460,
                "MaxAtt": 590,
                "MaxDef": 610,
                "MaxAgi": 440,
                "MaxWis": 330,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 528,
                "FamilyId": 7,
                "RankId": 6,
                "Number": 490,
                "Name": "Dora-in-Grey",
                "JapaneseName": "メルトア",
                "FrenchName": "Chiaravaggia",
                "Identifier": "dora-in-grey",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1250,
                "MaxMP": 510,
                "MaxAtt": 610,
                "MaxDef": 640,
                "MaxAgi": 410,
                "MaxWis": 710,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 297,
                "FamilyId": 6,
                "RankId": 3,
                "Number": 383,
                "Name": "Drackolyte",
                "JapaneseName": "メイジドラキー",
                "FrenchName": "Vampivorace",
                "Identifier": "drackolyte",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1330,
                "MaxMP": 430,
                "MaxAtt": 510,
                "MaxDef": 430,
                "MaxAgi": 550,
                "MaxWis": 600,
                "Trivia": "",
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 149,
                "FamilyId": 6,
                "RankId": 1,
                "Number": 355,
                "Name": "Dracky",
                "JapaneseName": "ドラキー",
                "FrenchName": "Vampivol",
                "Identifier": "dracky",
                "HP": 1,
                "MP": 2,
                "Att": 1,
                "Def": 2,
                "Agi": 5,
                "Wis": 2,
                "MaxHP": 1290,
                "MaxMP": 430,
                "MaxAtt": 490,
                "MaxDef": 420,
                "MaxAgi": 750,
                "MaxWis": 410,
                "Trivia": "These flapping pains in the neck only come out at night. They love nothing more than slurping up human blood, the fresher the better.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 484,
                "FamilyId": 6,
                "RankId": 5,
                "Number": 400,
                "Name": "Drackyma",
                "JapaneseName": "ドラキーマ",
                "FrenchName": "Vampivolle",
                "Identifier": "drackyma",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1260,
                "MaxMP": 530,
                "MaxAtt": 520,
                "MaxDef": 500,
                "MaxAgi": 570,
                "MaxWis": 650,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 151,
                "FamilyId": 2,
                "RankId": 2,
                "Number": 79,
                "Name": "Drag Racer",
                "JapaneseName": "ダッシュラン",
                "FrenchName": "Ptéracorne",
                "Identifier": "drag-racer",
                "HP": 1,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 1,
                "MaxHP": 1330,
                "MaxMP": 340,
                "MaxAtt": 620,
                "MaxDef": 480,
                "MaxAgi": 610,
                "MaxWis": 300,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 27,
                "FamilyId": 2,
                "RankId": 7,
                "Number": null,
                "Name": "Dragon Family (A)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "dragon-a",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 20,
                "FamilyId": 2,
                "RankId": 10,
                "Number": null,
                "Name": "Dragon Family (Any)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "dragon-any",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 26,
                "FamilyId": 2,
                "RankId": 6,
                "Number": null,
                "Name": "Dragon Family (B)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "dragon-b",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 25,
                "FamilyId": 2,
                "RankId": 5,
                "Number": null,
                "Name": "Dragon Family (C)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "dragon-c",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 24,
                "FamilyId": 2,
                "RankId": 4,
                "Number": null,
                "Name": "Dragon Family (D)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "dragon-d",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 23,
                "FamilyId": 2,
                "RankId": 3,
                "Number": null,
                "Name": "Dragon Family (E)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "dragon-e",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 22,
                "FamilyId": 2,
                "RankId": 2,
                "Number": null,
                "Name": "Dragon Family (F)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "dragon-f",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 21,
                "FamilyId": 2,
                "RankId": 1,
                "Number": null,
                "Name": "Dragon Family (G)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "dragon-g",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 28,
                "FamilyId": 2,
                "RankId": 8,
                "Number": null,
                "Name": "Dragon Family (S)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "dragon-s",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 29,
                "FamilyId": 2,
                "RankId": 9,
                "Number": null,
                "Name": "Dragon Family (X)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "dragon-x",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 358,
                "FamilyId": 2,
                "RankId": 4,
                "Number": 96,
                "Name": "Dragon Rider",
                "JapaneseName": "ドラゴンライダー",
                "FrenchName": "Dragonier",
                "Identifier": "dragon-rider",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 310,
                "MaxAtt": 570,
                "MaxDef": 470,
                "MaxAgi": 530,
                "MaxWis": 440,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 326,
                "FamilyId": 1,
                "RankId": 4,
                "Number": 33,
                "Name": "Dragon Slime",
                "JapaneseName": "スライムブレス",
                "FrenchName": "Gluandragon",
                "Identifier": "dragon-slime",
                "HP": 3,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 450,
                "MaxAtt": 550,
                "MaxDef": 420,
                "MaxAgi": 530,
                "MaxWis": 390,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 150,
                "FamilyId": 2,
                "RankId": 1,
                "Number": 65,
                "Name": "Dragonthorn",
                "JapaneseName": "いばらドラゴン",
                "FrenchName": "Dragronce",
                "Identifier": "dragonthorn",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1360,
                "MaxMP": 340,
                "MaxAtt": 570,
                "MaxDef": 610,
                "MaxAgi": 530,
                "MaxWis": 310,
                "Trivia": "Cursed thickets of thorn tangled into draconic shape. Those entwine in their terrifying clutches have no hope of escape.",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 591,
                "FamilyId": 4,
                "RankId": 6,
                "Number": 261,
                "Name": "Draguar",
                "JapaneseName": "ゲリュオン",
                "FrenchName": "Draguar",
                "Identifier": "draguar",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1320,
                "MaxMP": 340,
                "MaxAtt": 620,
                "MaxDef": 460,
                "MaxAgi": 540,
                "MaxWis": 500,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 152,
                "FamilyId": 1,
                "RankId": 2,
                "Number": 18,
                "Name": "Drake Slime",
                "JapaneseName": "ドラゴスライム",
                "FrenchName": "Gluancornu",
                "Identifier": "drake-slime",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 1,
                "MaxHP": 1380,
                "MaxMP": 460,
                "MaxAtt": 540,
                "MaxDef": 380,
                "MaxAgi": 550,
                "MaxWis": 360,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 589,
                "FamilyId": 2,
                "RankId": 6,
                "Number": 109,
                "Name": "Drakulard",
                "JapaneseName": "ギガントドラゴン",
                "FrenchName": "Draculard",
                "Identifier": "drakulard",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1400,
                "MaxMP": 270,
                "MaxAtt": 610,
                "MaxDef": 640,
                "MaxAgi": 420,
                "MaxWis": 330,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 313,
                "FamilyId": 2,
                "RankId": 3,
                "Number": 83,
                "Name": "Drakularge",
                "JapaneseName": "ギガントヒルズ",
                "FrenchName": "Dracularge",
                "Identifier": "drakularge",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1390,
                "MaxMP": 290,
                "MaxAtt": 630,
                "MaxDef": 620,
                "MaxAgi": 450,
                "MaxWis": 270,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 378,
                "FamilyId": 2,
                "RankId": 7,
                "Number": 124,
                "Name": "Dread Dragon",
                "JapaneseName": "ダースドラゴン",
                "FrenchName": "Dragorange",
                "Identifier": "dread-dragon",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 4,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1350,
                "MaxMP": 280,
                "MaxAtt": 560,
                "MaxDef": 570,
                "MaxAgi": 470,
                "MaxWis": 590,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 371,
                "FamilyId": 2,
                "RankId": 6,
                "Number": 112,
                "Name": "Dread Dragooner",
                "JapaneseName": "ハデスナイト",
                "FrenchName": "Dragonier de l'enfer",
                "Identifier": "dread-dragooner",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 4,
                "Wis": 3,
                "MaxHP": 1280,
                "MaxMP": 370,
                "MaxAtt": 630,
                "MaxDef": 430,
                "MaxAgi": 600,
                "MaxWis": 520,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 153,
                "FamilyId": 7,
                "RankId": 1,
                "Number": 435,
                "Name": "Drohl Drone",
                "JapaneseName": "ドロル",
                "FrenchName": "Mallusque",
                "Identifier": "drohl-drone",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1330,
                "MaxMP": 420,
                "MaxAtt": 530,
                "MaxDef": 500,
                "MaxAgi": 590,
                "MaxWis": 420,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 524,
                "FamilyId": 7,
                "RankId": 6,
                "Number": 483,
                "Name": "Drooling Ghoul",
                "JapaneseName": "スモールグール",
                "FrenchName": "Sméagoule",
                "Identifier": "drooling-ghoul",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1290,
                "MaxMP": 490,
                "MaxAtt": 570,
                "MaxDef": 430,
                "MaxAgi": 520,
                "MaxWis": 640,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 606,
                "FamilyId": 7,
                "RankId": 5,
                "Number": 475,
                "Name": "Dullahan",
                "JapaneseName": "デュラハーン",
                "FrenchName": "Décapitête",
                "Identifier": "dullahan",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1320,
                "MaxMP": 400,
                "MaxAtt": 500,
                "MaxDef": 590,
                "MaxAgi": 480,
                "MaxWis": 670,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 154,
                "FamilyId": 5,
                "RankId": 1,
                "Number": 279,
                "Name": "Eggsoskeleton",
                "JapaneseName": "からくりエッグ",
                "FrenchName": "Mécanœuf",
                "Identifier": "eggsoskeleton",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1370,
                "MaxMP": 360,
                "MaxAtt": 570,
                "MaxDef": 520,
                "MaxAgi": 510,
                "MaxWis": 380,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 351,
                "FamilyId": 1,
                "RankId": 7,
                "Number": 61,
                "Name": "Emperor Slime",
                "JapaneseName": "スライムエンペラー",
                "FrenchName": "Sultant gluant",
                "Identifier": "emperor-slime",
                "HP": 4,
                "MP": 3,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1380,
                "MaxMP": 390,
                "MaxAtt": 580,
                "MaxDef": 470,
                "MaxAgi": 420,
                "MaxWis": 520,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 437,
                "FamilyId": 4,
                "RankId": 7,
                "Number": 273,
                "Name": "Equinox",
                "JapaneseName": "黒竜丸",
                "FrenchName": "Équinocte",
                "Identifier": "equinox",
                "HP": 3,
                "MP": 3,
                "Att": 4,
                "Def": 3,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1300,
                "MaxMP": 400,
                "MaxAtt": 640,
                "MaxDef": 530,
                "MaxAgi": 570,
                "MaxWis": 350,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 155,
                "FamilyId": 5,
                "RankId": 2,
                "Number": 297,
                "Name": "Erazor Blade",
                "JapaneseName": "ひとくいサーベル",
                "FrenchName": "Cimetueur",
                "Identifier": "erazor-blade",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1310,
                "MaxMP": 360,
                "MaxAtt": 600,
                "MaxDef": 510,
                "MaxAgi": 570,
                "MaxWis": 450,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 156,
                "FamilyId": 5,
                "RankId": 3,
                "Number": 308,
                "Name": "Escudogre",
                "JapaneseName": "シールドオーガ",
                "FrenchName": "Blindogre",
                "Identifier": "escudogre",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1330,
                "MaxMP": 380,
                "MaxAtt": 610,
                "MaxDef": 720,
                "MaxAgi": 450,
                "MaxWis": 360,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 632,
                "FamilyId": 8,
                "RankId": 9,
                "Number": 519,
                "Name": "Estark",
                "JapaneseName": "エスターク",
                "FrenchName": "Estark",
                "Identifier": "estark",
                "HP": 5,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1400,
                "MaxMP": 290,
                "MaxAtt": 520,
                "MaxDef": 480,
                "MaxAgi": 470,
                "MaxWis": 550,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 354,
                "FamilyId": 2,
                "RankId": 2,
                "Number": 77,
                "Name": "Ethereal Serpent",
                "JapaneseName": "スカイドラゴン",
                "FrenchName": "Serpenlair",
                "Identifier": "ethereal-serpent",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 320,
                "MaxAtt": 590,
                "MaxDef": 530,
                "MaxAgi": 530,
                "MaxWis": 450,
                "Trivia": null,
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 617,
                "FamilyId": 4,
                "RankId": 7,
                "Number": 277,
                "Name": "Evil Sir Leopold",
                "JapaneseName": "魔犬レオパルド",
                "FrenchName": "Monsieur Léopold possédé",
                "Identifier": "evil-sir-leopold",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 3,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1310,
                "MaxMP": 440,
                "MaxAtt": 590,
                "MaxDef": 530,
                "MaxAgi": 580,
                "MaxWis": 350,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 421,
                "FamilyId": 4,
                "RankId": 4,
                "Number": 248,
                "Name": "Ewwnicorn",
                "JapaneseName": "ユニコーン",
                "FrenchName": "Cornefolle",
                "Identifier": "ewwnicorn",
                "HP": 3,
                "MP": 4,
                "Att": 1,
                "Def": 2,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1390,
                "MaxMP": 580,
                "MaxAtt": 330,
                "MaxDef": 370,
                "MaxAgi": 520,
                "MaxWis": 690,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 459,
                "FamilyId": 5,
                "RankId": 5,
                "Number": 335,
                "Name": "Face Invader",
                "JapaneseName": "ルバンカ",
                "FrenchName": "Obstructueur",
                "Identifier": "face-invader",
                "HP": 2,
                "MP": 3,
                "Att": 1,
                "Def": 2,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1350,
                "MaxMP": 530,
                "MaxAtt": 420,
                "MaxDef": 460,
                "MaxAgi": 500,
                "MaxWis": 670,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 400,
                "FamilyId": 3,
                "RankId": 5,
                "Number": 186,
                "Name": "Fandangow",
                "JapaneseName": "ダンスニードル",
                "FrenchName": "Cactak",
                "Identifier": "fandangow",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1310,
                "MaxMP": 430,
                "MaxAtt": 580,
                "MaxDef": 410,
                "MaxAgi": 560,
                "MaxWis": 540,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 157,
                "FamilyId": 4,
                "RankId": 1,
                "Number": 209,
                "Name": "Fat Rat",
                "JapaneseName": "おおねずみ",
                "FrenchName": "Gratatouille",
                "Identifier": "fat-rat",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 350,
                "MaxAtt": 570,
                "MaxDef": 490,
                "MaxAgi": 550,
                "MaxWis": 420,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 159,
                "FamilyId": 1,
                "RankId": 2,
                "Number": 11,
                "Name": "Feral Slime",
                "JapaneseName": "ジャングラー",
                "FrenchName": "Gluant à crinière",
                "Identifier": "feral-slime",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1390,
                "MaxMP": 270,
                "MaxAtt": 690,
                "MaxDef": 380,
                "MaxAgi": 430,
                "MaxWis": 450,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 158,
                "FamilyId": 4,
                "RankId": 1,
                "Number": 213,
                "Name": "Feralball",
                "JapaneseName": "ファーラット",
                "FrenchName": "Kotonfatal",
                "Identifier": "feralball",
                "HP": 2,
                "MP": 3,
                "Att": 1,
                "Def": 1,
                "Agi": 1,
                "Wis": 3,
                "MaxHP": 1420,
                "MaxMP": 570,
                "MaxAtt": 470,
                "MaxDef": 360,
                "MaxAgi": 370,
                "MaxWis": 610,
                "Trivia": "This fluffball is covered in green fur from top to toe. Though easily spooked, those with sharp eyes might spot something funny where this beastie's nose should be before it scrapers.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 516,
                "FamilyId": 7,
                "RankId": 4,
                "Number": 469,
                "Name": "Fightgeist",
                "JapaneseName": "メトロゴースト",
                "FrenchName": "Esprit tapeur",
                "Identifier": "fightgeist",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1360,
                "MaxMP": 340,
                "MaxAtt": 520,
                "MaxDef": 360,
                "MaxAgi": 540,
                "MaxWis": 640,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 405,
                "FamilyId": 3,
                "RankId": 6,
                "Number": 193,
                "Name": "Firebird",
                "JapaneseName": "ひくいどり",
                "FrenchName": "Aiglefeu",
                "Identifier": "firebird",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 4,
                "Wis": 3,
                "MaxHP": 1310,
                "MaxMP": 340,
                "MaxAtt": 560,
                "MaxDef": 490,
                "MaxAgi": 610,
                "MaxWis": 490,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 160,
                "FamilyId": 7,
                "RankId": 1,
                "Number": 437,
                "Name": "Firespirit",
                "JapaneseName": "メラゴースト",
                "FrenchName": "Feu follet",
                "Identifier": "firespirit",
                "HP": 1,
                "MP": 3,
                "Att": 1,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1390,
                "MaxMP": 520,
                "MaxAtt": 350,
                "MaxDef": 550,
                "MaxAgi": 470,
                "MaxWis": 630,
                "Trivia": "No-one knows for certain how these monsters came to be. Some believe they were born of the fiery 'Frizz' spell, while others thing they are the soulds of those who died with a burning desire for revenge.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 449,
                "FamilyId": 5,
                "RankId": 4,
                "Number": 320,
                "Name": "Firn Fiend",
                "JapaneseName": "ひょうがまじん",
                "FrenchName": "Glaglator",
                "Identifier": "firn-fiend",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1360,
                "MaxMP": 370,
                "MaxAtt": 570,
                "MaxDef": 520,
                "MaxAgi": 440,
                "MaxWis": 550,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 457,
                "FamilyId": 5,
                "RankId": 5,
                "Number": 331,
                "Name": "Flamethrower",
                "JapaneseName": "ほのおのせんし",
                "FrenchName": "Tizon",
                "Identifier": "flamethrower",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1360,
                "MaxMP": 450,
                "MaxAtt": 540,
                "MaxDef": 380,
                "MaxAgi": 500,
                "MaxWis": 550,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 364,
                "FamilyId": 2,
                "RankId": 5,
                "Number": 103,
                "Name": "Flapdragon",
                "JapaneseName": "コアトル",
                "FrenchName": "Toutouïvre",
                "Identifier": "flapdragon",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 4,
                "Wis": 1,
                "MaxHP": 1350,
                "MaxMP": 310,
                "MaxAtt": 630,
                "MaxDef": 470,
                "MaxAgi": 580,
                "MaxWis": 300,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 506,
                "FamilyId": 7,
                "RankId": 3,
                "Number": 457,
                "Name": "Float-o-Copier",
                "JapaneseName": "マネマネ",
                "FrenchName": "Feutocopieur",
                "Identifier": "float-o-copier",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1330,
                "MaxMP": 360,
                "MaxAtt": 590,
                "MaxDef": 360,
                "MaxAgi": 500,
                "MaxWis": 680,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 546,
                "FamilyId": 8,
                "RankId": 8,
                "Number": 517,
                "Name": "Fluffy",
                "JapaneseName": "わたぼう",
                "FrenchName": "Doudouleur",
                "Identifier": "fluffy",
                "HP": 4,
                "MP": 4,
                "Att": 3,
                "Def": 2,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 550,
                "MaxAtt": 530,
                "MaxDef": 370,
                "MaxAgi": 540,
                "MaxWis": 400,
                "Trivia": null,
                "EggTypeId": 4,
                "Notes": null
              },
              {
                "MonsterId": 571,
                "FamilyId": 6,
                "RankId": 3,
                "Number": 525,
                "Name": "Flurry Fiend",
                "JapaneseName": "フルーリーサタン",
                "FrenchName": null,
                "Identifier": "flurry-fiend",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 3,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1300,
                "MaxMP": 290,
                "MaxAtt": 570,
                "MaxDef": 520,
                "MaxAgi": 540,
                "MaxWis": 670,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 640,
                "FamilyId": 1,
                "RankId": 5,
                "Number": 44,
                "Name": "Flutter Slime",
                "JapaneseName": "スライムフェアリー",
                "FrenchName": "Slurpillon jaune",
                "Identifier": "flutter-slime",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 1,
                "Agi": 4,
                "Wis": 3,
                "MaxHP": 1320,
                "MaxMP": 500,
                "MaxAtt": 510,
                "MaxDef": 330,
                "MaxAgi": 610,
                "MaxWis": 550,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 455,
                "FamilyId": 5,
                "RankId": 5,
                "Number": 328,
                "Name": "Flying Saucers",
                "JapaneseName": "デスソーサー",
                "FrenchName": "Soucoupes volantes",
                "Identifier": "flying-saucers",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1390,
                "MaxMP": 280,
                "MaxAtt": 620,
                "MaxDef": 400,
                "MaxAgi": 480,
                "MaxWis": 460,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 161,
                "FamilyId": 2,
                "RankId": 2,
                "Number": 74,
                "Name": "Flython",
                "JapaneseName": "ウィングスネーク",
                "FrenchName": "Veninconda",
                "Identifier": "flython",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 1,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 310,
                "MaxAtt": 510,
                "MaxDef": 318,
                "MaxAgi": 722,
                "MaxWis": 450,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 602,
                "FamilyId": 3,
                "RankId": 6,
                "Number": 195,
                "Name": "Foebergine",
                "JapaneseName": "ブルベリーノ",
                "FrenchName": "Vénergine",
                "Identifier": "foebergine",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1390,
                "MaxMP": 390,
                "MaxAtt": 560,
                "MaxDef": 440,
                "MaxAgi": 480,
                "MaxWis": 430,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 162,
                "FamilyId": 5,
                "RankId": 2,
                "Number": 290,
                "Name": "Foo Dog",
                "JapaneseName": "あばれこまいぬ",
                "FrenchName": "Chienfernal",
                "Identifier": "foo-dog",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1350,
                "MaxMP": 400,
                "MaxAtt": 570,
                "MaxDef": 441,
                "MaxAgi": 489,
                "MaxWis": 550,
                "Trivia": "Hellish hounds employed in the underworld as ghastly guard dogs. Bloodthirsty to the bone, even fellow monsters give these mutts a wide berth.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 406,
                "FamilyId": 3,
                "RankId": 6,
                "Number": 194,
                "Name": "Fowl Beast",
                "JapaneseName": "ブラッドオックス",
                "FrenchName": "Ptaurodactyle",
                "Identifier": "fowl-beast",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1330,
                "MaxMP": 380,
                "MaxAtt": 630,
                "MaxDef": 520,
                "MaxAgi": 490,
                "MaxWis": 440,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 281,
                "FamilyId": 5,
                "RankId": 3,
                "Number": 312,
                "Name": "Freezing Fog",
                "JapaneseName": "フロストギズモ",
                "FrenchName": "Brumulus",
                "Identifier": "freezing-fog",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1330,
                "MaxMP": 420,
                "MaxAtt": 490,
                "MaxDef": 410,
                "MaxAgi": 540,
                "MaxWis": 690,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 106,
                "FamilyId": 1,
                "RankId": 1,
                "Number": 10,
                "Name": "Fright Bulb",
                "JapaneseName": "マンドラ",
                "FrenchName": "Hypnobulbe",
                "Identifier": "fright-bulb",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 490,
                "MaxAtt": 510,
                "MaxDef": 440,
                "MaxAgi": 510,
                "MaxWis": 490,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 522,
                "FamilyId": 7,
                "RankId": 5,
                "Number": 478,
                "Name": "Fright Knight",
                "JapaneseName": "ナイトリッチ",
                "FrenchName": "Seigneur malheur",
                "Identifier": "fright-knight",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 300,
                "MaxAtt": 630,
                "MaxDef": 470,
                "MaxAgi": 510,
                "MaxWis": 450,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 605,
                "FamilyId": 7,
                "RankId": 3,
                "Number": 453,
                "Name": "Frightful Conductor",
                "JapaneseName": "デスマエストロ",
                "FrenchName": "Mortchestre",
                "Identifier": "frightful-conductor",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1320,
                "MaxMP": 480,
                "MaxAtt": 460,
                "MaxDef": 520,
                "MaxAgi": 510,
                "MaxWis": 680,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 311,
                "FamilyId": 7,
                "RankId": 3,
                "Number": 454,
                "Name": "Frolicker",
                "JapaneseName": "ベロベロ",
                "FrenchName": "Salivard",
                "Identifier": "frolicker",
                "HP": 2,
                "MP": 1,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 320,
                "MaxAtt": 580,
                "MaxDef": 430,
                "MaxAgi": 550,
                "MaxWis": 450,
                "Trivia": "",
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 441,
                "FamilyId": 5,
                "RankId": 3,
                "Number": 307,
                "Name": "Fromage Fey",
                "JapaneseName": "ケミカルゼリー",
                "FrenchName": "Affromage fondu",
                "Identifier": "fromage-fey",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 1,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1370,
                "MaxMP": 530,
                "MaxAtt": 530,
                "MaxDef": 350,
                "MaxAgi": 450,
                "MaxWis": 580,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 164,
                "FamilyId": 5,
                "RankId": 1,
                "Number": 286,
                "Name": "Fromage Fray",
                "JapaneseName": "フォンデュ",
                "FrenchName": "Affromage frais",
                "Identifier": "fromage-fray",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1370,
                "MaxMP": 480,
                "MaxAtt": 500,
                "MaxDef": 400,
                "MaxAgi": 480,
                "MaxWis": 580,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 450,
                "FamilyId": 5,
                "RankId": 4,
                "Number": 322,
                "Name": "Frostburn",
                "JapaneseName": "ブリザード",
                "FrenchName": "Brûlegel",
                "Identifier": "frostburn",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 390,
                "MaxAtt": 580,
                "MaxDef": 500,
                "MaxAgi": 520,
                "MaxWis": 410,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 165,
                "FamilyId": 7,
                "RankId": 1,
                "Number": 429,
                "Name": "Funghoul",
                "JapaneseName": "おばけキノコ",
                "FrenchName": "Champigoule",
                "Identifier": "funghoul",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 420,
                "MaxAtt": 580,
                "MaxDef": 550,
                "MaxAgi": 500,
                "MaxWis": 410,
                "Trivia": "These great big gurning mushrooms spring up in their dozens in damp locales. They propagate by putting travellers to sleep and seeding them with their spores.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 585,
                "FamilyId": 8,
                "RankId": 8,
                "Number": 512,
                "Name": "Fuzzy",
                "JapaneseName": "ぴぴぼう",
                "FrenchName": "Pilou",
                "Identifier": "fuzzy",
                "HP": 4,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 4,
                "Wis": 4,
                "MaxHP": 1330,
                "MaxMP": 460,
                "MaxAtt": 540,
                "MaxDef": 310,
                "MaxAgi": 520,
                "MaxWis": 690,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 557,
                "FamilyId": 6,
                "RankId": 5,
                "Number": 398,
                "Name": "Gander",
                "JapaneseName": "デスペクテル",
                "FrenchName": "Vudœil",
                "Identifier": "gander",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 530,
                "MaxAtt": 540,
                "MaxDef": 500,
                "MaxAgi": 490,
                "MaxWis": 450,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 409,
                "FamilyId": 3,
                "RankId": 6,
                "Number": 198,
                "Name": "Gangleclaw",
                "JapaneseName": "ロックちょう",
                "FrenchName": "Serrial-killer",
                "Identifier": "gangleclaw",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 400,
                "MaxAtt": 600,
                "MaxDef": 430,
                "MaxAgi": 540,
                "MaxWis": 430,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 580,
                "FamilyId": 4,
                "RankId": 4,
                "Number": 241,
                "Name": "Gargoyle",
                "JapaneseName": "ガーゴイル",
                "FrenchName": "Gargouille",
                "Identifier": "gargoyle",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 420,
                "MaxAtt": 580,
                "MaxDef": 510,
                "MaxAgi": 520,
                "MaxWis": 410,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 272,
                "FamilyId": 3,
                "RankId": 2,
                "Number": 149,
                "Name": "Garuda",
                "JapaneseName": "ガルーダ",
                "FrenchName": "Faucondor",
                "Identifier": "garuda",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1270,
                "MaxMP": 430,
                "MaxAtt": 590,
                "MaxDef": 560,
                "MaxAgi": 580,
                "MaxWis": 490,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 355,
                "FamilyId": 2,
                "RankId": 3,
                "Number": 88,
                "Name": "Gasbagon",
                "JapaneseName": "フーセンドラゴン",
                "FrenchName": "Butanosaure",
                "Identifier": "gasbagon",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1400,
                "MaxMP": 300,
                "MaxAtt": 590,
                "MaxDef": 590,
                "MaxAgi": 410,
                "MaxWis": 410,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 349,
                "FamilyId": 1,
                "RankId": 7,
                "Number": 59,
                "Name": "Gem slime",
                "JapaneseName": "ゴールデンスライム",
                "FrenchName": "Gluandor",
                "Identifier": "gem-slime",
                "HP": 1,
                "MP": 5,
                "Att": 2,
                "Def": 5,
                "Agi": 5,
                "Wis": 5,
                "MaxHP": 280,
                "MaxMP": 750,
                "MaxAtt": 430,
                "MaxDef": 1200,
                "MaxAgi": 850,
                "MaxWis": 1030,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 166,
                "FamilyId": 7,
                "RankId": 1,
                "Number": 433,
                "Name": "Ghost",
                "JapaneseName": "ゴースト",
                "FrenchName": "Fantôme",
                "Identifier": "ghost",
                "HP": 1,
                "MP": 4,
                "Att": 1,
                "Def": 1,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1340,
                "MaxMP": 640,
                "MaxAtt": 470,
                "MaxDef": 270,
                "MaxAgi": 560,
                "MaxWis": 570,
                "Trivia": "Unfinished business in their previous lives prevents these poltergeists from ever being at peace. They're always trying to inflict to a fright one way or another, just for the attention.",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 491,
                "FamilyId": 6,
                "RankId": 6,
                "Number": 409,
                "Name": "Gigantes",
                "JapaneseName": "ギガンテス",
                "FrenchName": "Géant",
                "Identifier": "gigantes",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1400,
                "MaxMP": 270,
                "MaxAtt": 630,
                "MaxDef": 630,
                "MaxAgi": 430,
                "MaxWis": 280,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 563,
                "FamilyId": 4,
                "RankId": 4,
                "Number": 243,
                "Name": "Giruffian",
                "JapaneseName": "ジラフマスター",
                "FrenchName": "Scélérafe",
                "Identifier": "giruffian",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1350,
                "MaxMP": 340,
                "MaxAtt": 580,
                "MaxDef": 510,
                "MaxAgi": 440,
                "MaxWis": 610,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 626,
                "FamilyId": 4,
                "RankId": 5,
                "Number": 258,
                "Name": "Gnumesis",
                "JapaneseName": "まかいじゅう",
                "FrenchName": "Gnoumésis",
                "Identifier": "gnumesis",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1390,
                "MaxMP": 340,
                "MaxAtt": 620,
                "MaxDef": 560,
                "MaxAgi": 460,
                "MaxWis": 280,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 610,
                "FamilyId": 4,
                "RankId": 7,
                "Number": 275,
                "Name": "Gnuriel",
                "JapaneseName": "デスゴーゴン",
                "FrenchName": "Gnoucifer",
                "Identifier": "gnuriel",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 4,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 280,
                "MaxAtt": 610,
                "MaxDef": 640,
                "MaxAgi": 460,
                "MaxWis": 400,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 464,
                "FamilyId": 5,
                "RankId": 6,
                "Number": 340,
                "Name": "Golem",
                "JapaneseName": "ゴーレム",
                "FrenchName": "Golem",
                "Identifier": "golem",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 5,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 280,
                "MaxAtt": 630,
                "MaxDef": 690,
                "MaxAgi": 400,
                "MaxWis": 390,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 486,
                "FamilyId": 6,
                "RankId": 5,
                "Number": 403,
                "Name": "Goobonce",
                "JapaneseName": "ブルーイーター",
                "FrenchName": "Casse-caboche",
                "Identifier": "ice-breaker",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1300,
                "MaxMP": 330,
                "MaxAtt": 660,
                "MaxDef": 430,
                "MaxAgi": 580,
                "MaxWis": 460,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 282,
                "FamilyId": 5,
                "RankId": 3,
                "Number": 303,
                "Name": "Goodybag",
                "JapaneseName": "おどるほうせき",
                "FrenchName": "Sacatrésor",
                "Identifier": "goodybag",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1290,
                "MaxMP": 490,
                "MaxAtt": 470,
                "MaxDef": 620,
                "MaxAgi": 530,
                "MaxWis": 630,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 347,
                "FamilyId": 1,
                "RankId": 6,
                "Number": 57,
                "Name": "Goomulonimbus",
                "JapaneseName": "ふうらいスライム",
                "FrenchName": "Glumulonimbus",
                "Identifier": "goomulonimbus",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 1,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 430,
                "MaxAtt": 590,
                "MaxDef": 260,
                "MaxAgi": 610,
                "MaxWis": 450,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 167,
                "FamilyId": 1,
                "RankId": 1,
                "Number": 2,
                "Name": "Goonache Goodie",
                "JapaneseName": "スライムコロネ",
                "FrenchName": "Gluanduja",
                "Identifier": "goonache-goodie",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1390,
                "MaxMP": 450,
                "MaxAtt": 560,
                "MaxDef": 420,
                "MaxAgi": 420,
                "MaxWis": 510,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 353,
                "FamilyId": 1,
                "RankId": 8,
                "Number": 63,
                "Name": "Grandpa Slime",
                "JapaneseName": "グランスライム",
                "FrenchName": "Gluancien",
                "Identifier": "grandpa-slime",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 5,
                "Agi": 3,
                "Wis": 5,
                "MaxHP": 1270,
                "MaxMP": 450,
                "MaxAtt": 500,
                "MaxDef": 630,
                "MaxAgi": 480,
                "MaxWis": 780,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 568,
                "FamilyId": 5,
                "RankId": 5,
                "Number": 326,
                "Name": "Graven Idol",
                "JapaneseName": "王のはかもり",
                "FrenchName": "Reliqtus",
                "Identifier": "graven-idol",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 4,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1310,
                "MaxMP": 500,
                "MaxAtt": 460,
                "MaxDef": 630,
                "MaxAgi": 450,
                "MaxWis": 710,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 357,
                "FamilyId": 2,
                "RankId": 4,
                "Number": 92,
                "Name": "Great Argon Lizard",
                "JapaneseName": "アルゴングレート",
                "FrenchName": "Grand lézard argon",
                "Identifier": "great-argon-lizard",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1390,
                "MaxMP": 350,
                "MaxAtt": 650,
                "MaxDef": 600,
                "MaxAgi": 420,
                "MaxWis": 250,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 369,
                "FamilyId": 2,
                "RankId": 6,
                "Number": 110,
                "Name": "Great Dragon",
                "JapaneseName": "グレイトドラゴン",
                "FrenchName": "Super dragon",
                "Identifier": "great-dragon",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1390,
                "MaxMP": 270,
                "MaxAtt": 620,
                "MaxDef": 570,
                "MaxAgi": 450,
                "MaxWis": 360,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 611,
                "FamilyId": 5,
                "RankId": 7,
                "Number": 349,
                "Name": "Great Keeper",
                "JapaneseName": "てんのもんばん",
                "FrenchName": "Mastodoré",
                "Identifier": "great-keeper",
                "HP": 4,
                "MP": 2,
                "Att": 3,
                "Def": 5,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1440,
                "MaxMP": 330,
                "MaxAtt": 550,
                "MaxDef": 680,
                "MaxAgi": 380,
                "MaxWis": 270,
                "Trivia": null,
                "EggTypeId": 4,
                "Notes": null
              },
              {
                "MonsterId": 552,
                "FamilyId": 4,
                "RankId": 4,
                "Number": 242,
                "Name": "Great Sabercat",
                "JapaneseName": "キラーパンサー",
                "FrenchName": "Smilodon",
                "Identifier": "great-sabercat",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 300,
                "MaxAtt": 640,
                "MaxDef": 440,
                "MaxAgi": 580,
                "MaxWis": 360,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 168,
                "FamilyId": 4,
                "RankId": 1,
                "Number": 214,
                "Name": "Great Sabrecub",
                "JapaneseName": "ベビーパンサー",
                "FrenchName": "Smilodon de lait",
                "Identifier": "great-sabrecub",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1390,
                "MaxMP": 290,
                "MaxAtt": 590,
                "MaxDef": 540,
                "MaxAgi": 530,
                "MaxWis": 270,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 312,
                "FamilyId": 4,
                "RankId": 8,
                "Number": 278,
                "Name": "Greater Platypink",
                "JapaneseName": "ももいろキング",
                "FrenchName": "Grornithox rose",
                "Identifier": "greater-platypink",
                "HP": 5,
                "MP": 3,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1420,
                "MaxMP": 410,
                "MaxAtt": 520,
                "MaxDef": 570,
                "MaxAgi": 380,
                "MaxWis": 440,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 427,
                "FamilyId": 4,
                "RankId": 5,
                "Number": 256,
                "Name": "Greater Platypunk",
                "JapaneseName": "ビッグももんじゃ",
                "FrenchName": "Grornithox",
                "Identifier": "greater-platypunk",
                "HP": 3,
                "MP": 1,
                "Att": 2,
                "Def": 4,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1460,
                "MaxMP": 310,
                "MaxAtt": 520,
                "MaxDef": 660,
                "MaxAgi": 380,
                "MaxWis": 290,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 590,
                "FamilyId": 7,
                "RankId": 6,
                "Number": 488,
                "Name": "Green Bogey",
                "JapaneseName": "キラーシャドー",
                "FrenchName": "Verctoplasme",
                "Identifier": "green-bogey",
                "HP": 2,
                "MP": 4,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1280,
                "MaxMP": 560,
                "MaxAtt": 580,
                "MaxDef": 430,
                "MaxAgi": 500,
                "MaxWis": 630,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 321,
                "FamilyId": 2,
                "RankId": 3,
                "Number": 87,
                "Name": "Green Dragon",
                "JapaneseName": "ドラゴン",
                "FrenchName": "Dragon vert",
                "Identifier": "green-dragon",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 280,
                "MaxAtt": 630,
                "MaxDef": 540,
                "MaxAgi": 510,
                "MaxWis": 440,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 169,
                "FamilyId": 6,
                "RankId": 1,
                "Number": 353,
                "Name": "Gremlin",
                "JapaneseName": "グレムリン",
                "FrenchName": "Gremlin",
                "Identifier": "gremlin",
                "HP": 1,
                "MP": 4,
                "Att": 1,
                "Def": 1,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1360,
                "MaxMP": 650,
                "MaxAtt": 450,
                "MaxDef": 270,
                "MaxAgi": 500,
                "MaxWis": 640,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 380,
                "FamilyId": 2,
                "RankId": 8,
                "Number": 128,
                "Name": "Greygnarl",
                "JapaneseName": "グレイナル",
                "FrenchName": "Grizius",
                "Identifier": "greygnarl",
                "HP": 4,
                "MP": 1,
                "Att": 3,
                "Def": 3,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1360,
                "MaxMP": 280,
                "MaxAtt": 570,
                "MaxDef": 470,
                "MaxAgi": 500,
                "MaxWis": 570,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 569,
                "FamilyId": 3,
                "RankId": 5,
                "Number": 180,
                "Name": "Grillerpillar",
                "JapaneseName": "かえんムカデ",
                "FrenchName": "Charbombyx",
                "Identifier": "grillerpillar",
                "HP": 3,
                "MP": 2,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1400,
                "MaxMP": 330,
                "MaxAtt": 530,
                "MaxDef": 550,
                "MaxAgi": 460,
                "MaxWis": 440,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 480,
                "FamilyId": 6,
                "RankId": 5,
                "Number": 395,
                "Name": "Grim Keeper",
                "JapaneseName": "じごくのもんばん",
                "FrenchName": "Grand faucheur",
                "Identifier": "grim-keeper",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1320,
                "MaxMP": 390,
                "MaxAtt": 590,
                "MaxDef": 480,
                "MaxAgi": 560,
                "MaxWis": 450,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 513,
                "FamilyId": 7,
                "RankId": 4,
                "Number": 466,
                "Name": "Grim Rider",
                "JapaneseName": "ボーンナイト",
                "FrenchName": "Cavalier fantôme",
                "Identifier": "grim-rider",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 350,
                "MaxAtt": 570,
                "MaxDef": 450,
                "MaxAgi": 560,
                "MaxWis": 400,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 619,
                "FamilyId": 7,
                "RankId": 5,
                "Number": 480,
                "Name": "Grincinerator",
                "JapaneseName": "黄泉のほのお",
                "FrenchName": "Vert follet",
                "Identifier": "grincinerator",
                "HP": 3,
                "MP": 2,
                "Att": 1,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1400,
                "MaxMP": 400,
                "MaxAtt": 420,
                "MaxDef": 590,
                "MaxAgi": 530,
                "MaxWis": 410,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 310,
                "FamilyId": 7,
                "RankId": 3,
                "Number": 448,
                "Name": "Grinferno",
                "JapaneseName": "きつねび",
                "FrenchName": "Bleu follet",
                "Identifier": "grinferno",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1380,
                "MaxMP": 390,
                "MaxAtt": 460,
                "MaxDef": 560,
                "MaxAgi": 530,
                "MaxWis": 450,
                "Trivia": "",
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 412,
                "FamilyId": 3,
                "RankId": 7,
                "Number": 202,
                "Name": "Gripevine",
                "JapaneseName": "ローズバトラー",
                "FrenchName": "Dangerose",
                "Identifier": "gripevine",
                "HP": 4,
                "MP": 3,
                "Att": 3,
                "Def": 4,
                "Agi": 1,
                "Wis": 4,
                "MaxHP": 1400,
                "MaxMP": 420,
                "MaxAtt": 540,
                "MaxDef": 610,
                "MaxAgi": 250,
                "MaxWis": 690,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 526,
                "FamilyId": 7,
                "RankId": 6,
                "Number": 486,
                "Name": "Grotwyrm",
                "JapaneseName": "ドラゴンコープス",
                "FrenchName": "Décomposaure",
                "Identifier": "grotwyrm",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1380,
                "MaxMP": 370,
                "MaxAtt": 570,
                "MaxDef": 440,
                "MaxAgi": 470,
                "MaxWis": 490,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 494,
                "FamilyId": 6,
                "RankId": 6,
                "Number": 413,
                "Name": "Grrrgoyle",
                "JapaneseName": "ホラービースト",
                "FrenchName": "Grrrgouille",
                "Identifier": "grrrgoyle",
                "HP": 3,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1390,
                "MaxMP": 380,
                "MaxAtt": 520,
                "MaxDef": 380,
                "MaxAgi": 550,
                "MaxWis": 440,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 470,
                "FamilyId": 6,
                "RankId": 4,
                "Number": 384,
                "Name": "Gryphon",
                "JapaneseName": "サイレス",
                "FrenchName": "Griffon",
                "Identifier": "gryphon",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 470,
                "MaxAtt": 600,
                "MaxDef": 490,
                "MaxAgi": 460,
                "MaxWis": 420,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 170,
                "FamilyId": 4,
                "RankId": 2,
                "Number": 220,
                "Name": "Guaardvark",
                "JapaneseName": "スカルガルー",
                "FrenchName": "Kangouffre",
                "Identifier": "guaardvark",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 1,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 450,
                "MaxAtt": 630,
                "MaxDef": 360,
                "MaxAgi": 450,
                "MaxWis": 490,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 372,
                "FamilyId": 2,
                "RankId": 6,
                "Number": 113,
                "Name": "Hacksaurus",
                "JapaneseName": "バトルレックス",
                "FrenchName": "Hachosaure",
                "Identifier": "hacksaurus",
                "HP": 3,
                "MP": 1,
                "Att": 4,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1320,
                "MaxMP": 300,
                "MaxAtt": 680,
                "MaxDef": 480,
                "MaxAgi": 550,
                "MaxWis": 380,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 395,
                "FamilyId": 3,
                "RankId": 4,
                "Number": 178,
                "Name": "Hades Condor",
                "JapaneseName": "ヘルコンドル",
                "FrenchName": "Condor Infernal",
                "Identifier": "hades-condor",
                "HP": 3,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1410,
                "MaxMP": 400,
                "MaxAtt": 550,
                "MaxDef": 470,
                "MaxAgi": 480,
                "MaxWis": 330,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 280,
                "FamilyId": 4,
                "RankId": 3,
                "Number": 233,
                "Name": "Ham Shamwitch",
                "JapaneseName": "トンブレロ",
                "FrenchName": "Groin mage",
                "Identifier": "ham-shamwitch",
                "HP": 2,
                "MP": 3,
                "Att": 1,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1390,
                "MaxMP": 560,
                "MaxAtt": 440,
                "MaxDef": 460,
                "MaxAgi": 435,
                "MaxWis": 570,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 171,
                "FamilyId": 4,
                "RankId": 1,
                "Number": 208,
                "Name": "Hammerhood",
                "JapaneseName": "おおきづち",
                "FrenchName": "Marteleur",
                "Identifier": "hammerhood",
                "HP": 1,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1390,
                "MaxMP": 310,
                "MaxAtt": 660,
                "MaxDef": 520,
                "MaxAgi": 440,
                "MaxWis": 310,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 462,
                "FamilyId": 5,
                "RankId": 6,
                "Number": 338,
                "Name": "Hard-Boiled Eggsoskeleton",
                "JapaneseName": "グレイトボンバー",
                "FrenchName": "Mécanœuf dur",
                "Identifier": "hard-boiled-eggsoskeleton",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1410,
                "MaxMP": 340,
                "MaxAtt": 560,
                "MaxDef": 590,
                "MaxAgi": 430,
                "MaxWis": 350,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 542,
                "FamilyId": 8,
                "RankId": 8,
                "Number": 511,
                "Name": "Hargon",
                "JapaneseName": "ハーゴン",
                "FrenchName": "Kaos",
                "Identifier": "hargon",
                "HP": 4,
                "MP": 4,
                "Att": 2,
                "Def": 3,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1390,
                "MaxMP": 490,
                "MaxAtt": 440,
                "MaxDef": 480,
                "MaxAgi": 440,
                "MaxWis": 690,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 316,
                "FamilyId": 5,
                "RankId": 3,
                "Number": 309,
                "Name": "Harmour",
                "JapaneseName": "デビルアーマー",
                "FrenchName": "Hauberserker",
                "Identifier": "harmour",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 290,
                "MaxAtt": 610,
                "MaxDef": 690,
                "MaxAgi": 420,
                "MaxWis": 420,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 172,
                "FamilyId": 4,
                "RankId": 2,
                "Number": 224,
                "Name": "Hawk Man",
                "JapaneseName": "ホークマン",
                "FrenchName": "Gerfaut",
                "Identifier": "hawk-man",
                "HP": 1,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1310,
                "MaxMP": 420,
                "MaxAtt": 630,
                "MaxDef": 430,
                "MaxAgi": 560,
                "MaxWis": 430,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 562,
                "FamilyId": 7,
                "RankId": 6,
                "Number": 485,
                "Name": "Headless Horseman",
                "JapaneseName": "デュラハンナイト",
                "FrenchName": "Décapiteur",
                "Identifier": "headless-horseman",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 4,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1320,
                "MaxMP": 330,
                "MaxAtt": 580,
                "MaxDef": 620,
                "MaxAgi": 530,
                "MaxWis": 450,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 104,
                "FamilyId": 1,
                "RankId": 1,
                "Number": 8,
                "Name": "Healslime",
                "JapaneseName": "ホイミスライム",
                "FrenchName": "Médigluant",
                "Identifier": "healslime",
                "HP": 1,
                "MP": 3,
                "Att": 1,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1320,
                "MaxMP": 600,
                "MaxAtt": 350,
                "MaxDef": 410,
                "MaxAgi": 630,
                "MaxWis": 650,
                "Trivia": "These soft-centred slimes simply cannot stand by when they spy someone in need. Word has it there's one in particular who travels far and wide in pursuit of his dreams of becoming human.",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 367,
                "FamilyId": 2,
                "RankId": 5,
                "Number": 108,
                "Name": "Heligator",
                "JapaneseName": "ワニバーン",
                "FrenchName": "Aligatueur",
                "Identifier": "heligator",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1400,
                "MaxMP": 330,
                "MaxAtt": 610,
                "MaxDef": 640,
                "MaxAgi": 410,
                "MaxWis": 290,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 529,
                "FamilyId": 7,
                "RankId": 7,
                "Number": 493,
                "Name": "Hell Gladiator",
                "JapaneseName": "ヘルクラッシャー",
                "FrenchName": "Gladiateur infernal",
                "Identifier": "hell-gladiator",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1310,
                "MaxMP": 440,
                "MaxAtt": 600,
                "MaxDef": 390,
                "MaxAgi": 520,
                "MaxWis": 590,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 174,
                "FamilyId": 5,
                "RankId": 3,
                "Number": 311,
                "Name": "Hell Niño",
                "JapaneseName": "ヒートギズモ",
                "FrenchName": "Cramulus",
                "Identifier": "hell-nino",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1310,
                "MaxMP": 420,
                "MaxAtt": 520,
                "MaxDef": 430,
                "MaxAgi": 570,
                "MaxWis": 630,
                "Trivia": "",
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 517,
                "FamilyId": 7,
                "RankId": 5,
                "Number": 471,
                "Name": "Hellbound Hair-Raiser",
                "JapaneseName": "サンダーシャウト",
                "FrenchName": "Ligotonnerre",
                "Identifier": "hellbound-hair-raiser",
                "HP": 3,
                "MP": 1,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1380,
                "MaxMP": 300,
                "MaxAtt": 520,
                "MaxDef": 560,
                "MaxAgi": 460,
                "MaxWis": 560,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 173,
                "FamilyId": 7,
                "RankId": 2,
                "Number": 446,
                "Name": "Hellbound Horror",
                "JapaneseName": "やみしばり",
                "FrenchName": "Ligoterreur",
                "Identifier": "hellbound-horror",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1320,
                "MaxMP": 440,
                "MaxAtt": 550,
                "MaxDef": 430,
                "MaxAgi": 520,
                "MaxWis": 610,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 422,
                "FamilyId": 4,
                "RankId": 5,
                "Number": 251,
                "Name": "Hellion",
                "JapaneseName": "アームライオン",
                "FrenchName": "Trublion",
                "Identifier": "hellion",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1390,
                "MaxMP": 340,
                "MaxAtt": 570,
                "MaxDef": 530,
                "MaxAgi": 440,
                "MaxWis": 450,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 550,
                "FamilyId": 7,
                "RankId": 6,
                "Number": 487,
                "Name": "Hellspawn",
                "JapaneseName": "フェイスボール",
                "FrenchName": "Rejeton de l'enfer",
                "Identifier": "hellspawn",
                "HP": 2,
                "MP": 3,
                "Att": 1,
                "Def": 5,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1290,
                "MaxMP": 480,
                "MaxAtt": 420,
                "MaxDef": 690,
                "MaxAgi": 540,
                "MaxWis": 650,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 489,
                "FamilyId": 6,
                "RankId": 6,
                "Number": 406,
                "Name": "Hocus-Poker",
                "JapaneseName": "アークマージ",
                "FrenchName": "Manipulatueur",
                "Identifier": "hocus-poker",
                "HP": 3,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1350,
                "MaxMP": 420,
                "MaxAtt": 470,
                "MaxDef": 450,
                "MaxAgi": 510,
                "MaxWis": 670,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 175,
                "FamilyId": 6,
                "RankId": 2,
                "Number": 366,
                "Name": "Hood",
                "JapaneseName": "ごろつき",
                "FrenchName": "Bourreau",
                "Identifier": "hood",
                "HP": 2,
                "MP": 1,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1400,
                "MaxMP": 330,
                "MaxAtt": 580,
                "MaxDef": 510,
                "MaxAgi": 500,
                "MaxWis": 300,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 176,
                "FamilyId": 6,
                "RankId": 3,
                "Number": 377,
                "Name": "Hooper Trooper",
                "JapaneseName": "サタンフーラー",
                "FrenchName": "Déhanchard",
                "Identifier": "hooper-trooper",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1340,
                "MaxMP": 490,
                "MaxAtt": 530,
                "MaxDef": 410,
                "MaxAgi": 460,
                "MaxWis": 660,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 177,
                "FamilyId": 5,
                "RankId": 2,
                "Number": 291,
                "Name": "Horriflying Saucers",
                "JapaneseName": "おばけプレート",
                "FrenchName": "Soucoupes affolantes",
                "Identifier": "horriflying-saucers",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1410,
                "MaxMP": 260,
                "MaxAtt": 630,
                "MaxDef": 380,
                "MaxAgi": 470,
                "MaxWis": 420,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 178,
                "FamilyId": 5,
                "RankId": 2,
                "Number": 300,
                "Name": "Hunter Mech",
                "JapaneseName": "メタルハンター",
                "FrenchName": "Mécachasseur",
                "Identifier": "hunter-mech",
                "HP": 1,
                "MP": 1,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1330,
                "MaxMP": 300,
                "MaxAtt": 680,
                "MaxDef": 540,
                "MaxAgi": 510,
                "MaxWis": 360,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 603,
                "FamilyId": 6,
                "RankId": 6,
                "Number": 414,
                "Name": "Hyperanemon",
                "JapaneseName": "ライオネック",
                "FrenchName": "Hyperanémox",
                "Identifier": "hyperanemon",
                "HP": 3,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1340,
                "MaxMP": 470,
                "MaxAtt": 520,
                "MaxDef": 390,
                "MaxAgi": 520,
                "MaxWis": 600,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 423,
                "FamilyId": 4,
                "RankId": 5,
                "Number": 252,
                "Name": "Hyperboarean",
                "JapaneseName": "アバランチャー",
                "FrenchName": "Frappochère",
                "Identifier": "hyperboarean",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1390,
                "MaxMP": 330,
                "MaxAtt": 610,
                "MaxDef": 530,
                "MaxAgi": 480,
                "MaxWis": 300,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 471,
                "FamilyId": 6,
                "RankId": 4,
                "Number": 385,
                "Name": "Hypothermion",
                "JapaneseName": "シャドーサタン",
                "FrenchName": "Hypothermiox",
                "Identifier": "hypothermion",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1320,
                "MaxMP": 430,
                "MaxAtt": 530,
                "MaxDef": 470,
                "MaxAgi": 540,
                "MaxWis": 580,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 179,
                "FamilyId": 6,
                "RankId": 2,
                "Number": 371,
                "Name": "Imp",
                "JapaneseName": "ベビーサタン",
                "FrenchName": "Diablotin",
                "Identifier": "imp",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1300,
                "MaxMP": 290,
                "MaxAtt": 570,
                "MaxDef": 520,
                "MaxAgi": 540,
                "MaxWis": 670,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 608,
                "FamilyId": 2,
                "RankId": 7,
                "Number": 122,
                "Name": "Infernal Serpent",
                "JapaneseName": "サラマンダー",
                "FrenchName": "Serpenfer",
                "Identifier": "infernal-serpent",
                "HP": 4,
                "MP": 2,
                "Att": 4,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1410,
                "MaxMP": 350,
                "MaxAtt": 630,
                "MaxDef": 420,
                "MaxAgi": 390,
                "MaxWis": 450,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 286,
                "FamilyId": 7,
                "RankId": 3,
                "Number": 458,
                "Name": "Iron Maiden",
                "JapaneseName": "メイデンドール",
                "FrenchName": "Poupiège",
                "Identifier": "iron-maiden",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 4,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1280,
                "MaxMP": 460,
                "MaxAtt": 550,
                "MaxDef": 690,
                "MaxAgi": 470,
                "MaxWis": 590,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 374,
                "FamilyId": 2,
                "RankId": 6,
                "Number": 117,
                "Name": "Iron Tortoise",
                "JapaneseName": "ランドアーマー",
                "FrenchName": "Tortueféroce",
                "Identifier": "iron-tortoise",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 5,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 320,
                "MaxAtt": 590,
                "MaxDef": 690,
                "MaxAgi": 380,
                "MaxWis": 470,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 180,
                "FamilyId": 4,
                "RankId": 3,
                "Number": 237,
                "Name": "Jailcat",
                "JapaneseName": "プリズニャン",
                "FrenchName": "Chagriffeur",
                "Identifier": "jailcat",
                "HP": 2,
                "MP": 1,
                "Att": 2,
                "Def": 3,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1320,
                "MaxMP": 310,
                "MaxAtt": 580,
                "MaxDef": 530,
                "MaxAgi": 530,
                "MaxWis": 560,
                "Trivia": "",
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 181,
                "FamilyId": 2,
                "RankId": 2,
                "Number": 80,
                "Name": "Jargon",
                "JapaneseName": "デンデン竜",
                "FrenchName": "Saint-berneur",
                "Identifier": "jargon",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1390,
                "MaxMP": 280,
                "MaxAtt": 650,
                "MaxDef": 590,
                "MaxAgi": 430,
                "MaxWis": 310,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 543,
                "FamilyId": 8,
                "RankId": 8,
                "Number": 513,
                "Name": "Jasper Unbound",
                "JapaneseName": "魔軍司令ホメロス",
                "FrenchName": "Jasper déchaîné",
                "Identifier": "jasper-unbound",
                "HP": 4,
                "MP": 3,
                "Att": 3,
                "Def": 3,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1330,
                "MaxMP": 470,
                "MaxAtt": 510,
                "MaxDef": 530,
                "MaxAgi": 460,
                "MaxWis": 640,
                "Trivia": null,
                "EggTypeId": 4,
                "Notes": null
              },
              {
                "MonsterId": 334,
                "FamilyId": 1,
                "RankId": 5,
                "Number": 42,
                "Name": "Jester Slime",
                "JapaneseName": "スライムジョーカー",
                "FrenchName": "Slurpitre",
                "Identifier": "jester-slime",
                "HP": 2,
                "MP": 4,
                "Att": 1,
                "Def": 2,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1300,
                "MaxMP": 660,
                "MaxAtt": 400,
                "MaxDef": 410,
                "MaxAgi": 570,
                "MaxWis": 690,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 288,
                "FamilyId": 6,
                "RankId": 3,
                "Number": 381,
                "Name": "Jinkster",
                "JapaneseName": "ひとつめピエロ",
                "FrenchName": "Fée lée",
                "Identifier": "jinkster",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 1,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1330,
                "MaxMP": 560,
                "MaxAtt": 490,
                "MaxDef": 350,
                "MaxAgi": 530,
                "MaxWis": 630,
                "Trivia": "",
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 429,
                "FamilyId": 4,
                "RankId": 5,
                "Number": 259,
                "Name": "Jowler",
                "JapaneseName": "マムー",
                "FrenchName": "Crinocéphale",
                "Identifier": "jowler",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1410,
                "MaxMP": 300,
                "MaxAtt": 620,
                "MaxDef": 540,
                "MaxAgi": 440,
                "MaxWis": 300,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 492,
                "FamilyId": 6,
                "RankId": 6,
                "Number": 410,
                "Name": "Jugular joker",
                "JapaneseName": "キラージャック",
                "FrenchName": "Grobouffon",
                "Identifier": "jugular-joker",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1330,
                "MaxMP": 350,
                "MaxAtt": 580,
                "MaxDef": 510,
                "MaxAgi": 590,
                "MaxWis": 380,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 182,
                "FamilyId": 4,
                "RankId": 3,
                "Number": 229,
                "Name": "Jumping Jackal",
                "JapaneseName": "かくとうパンサー",
                "FrenchName": "Carnigore",
                "Identifier": "jumping-jackal",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 1,
                "MaxHP": 1350,
                "MaxMP": 310,
                "MaxAtt": 630,
                "MaxDef": 440,
                "MaxAgi": 590,
                "MaxWis": 310,
                "Trivia": "",
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 183,
                "FamilyId": 3,
                "RankId": 1,
                "Number": 144,
                "Name": "Khalamari Kid",
                "JapaneseName": "プチアーノン",
                "FrenchName": "Khalamarmot",
                "Identifier": "khalamari-kid",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1400,
                "MaxMP": 520,
                "MaxAtt": 520,
                "MaxDef": 460,
                "MaxAgi": 400,
                "MaxWis": 480,
                "Trivia": "These squid-like squirts are baby khalamari. Though small in stature, they're as tough as any full-grown sea-dweller.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 184,
                "FamilyId": 2,
                "RankId": 1,
                "Number": 72,
                "Name": "Killer Gila",
                "JapaneseName": "ポイズンリザード",
                "FrenchName": "Batratueur",
                "Identifier": "killer-gila",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 430,
                "MaxAtt": 610,
                "MaxDef": 430,
                "MaxAgi": 420,
                "MaxWis": 500,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 185,
                "FamilyId": 3,
                "RankId": 1,
                "Number": 138,
                "Name": "Killerpillar",
                "JapaneseName": "キャタピラー",
                "FrenchName": "Furibombyx",
                "Identifier": "killerpillar",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1320,
                "MaxMP": 400,
                "MaxAtt": 590,
                "MaxDef": 550,
                "MaxAgi": 500,
                "MaxWis": 490,
                "Trivia": "Though these creepy-crawlies might look like larvae, they are in fact fully grown. They keep themselves warm in cold weather by rolling up into snug little balls.",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 442,
                "FamilyId": 5,
                "RankId": 4,
                "Number": 313,
                "Name": "Killing Machine",
                "JapaneseName": "キラーマシン",
                "FrenchName": "Machine à tuer",
                "Identifier": "killing-machine",
                "HP": 1,
                "MP": 2,
                "Att": 4,
                "Def": 4,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1240,
                "MaxMP": 350,
                "MaxAtt": 690,
                "MaxDef": 660,
                "MaxAgi": 540,
                "MaxWis": 470,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 330,
                "FamilyId": 1,
                "RankId": 4,
                "Number": 38,
                "Name": "King Bubble Slime",
                "JapaneseName": "バブルキング",
                "FrenchName": "Roi gluanbulle",
                "Identifier": "king-bubble-slime",
                "HP": 3,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 1,
                "Wis": 3,
                "MaxHP": 1450,
                "MaxMP": 480,
                "MaxAtt": 470,
                "MaxDef": 500,
                "MaxAgi": 270,
                "MaxWis": 640,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 344,
                "FamilyId": 1,
                "RankId": 6,
                "Number": 54,
                "Name": "King Cureslime",
                "JapaneseName": "スライムベホマズン",
                "FrenchName": "Roi guérigluant",
                "Identifier": "king-cureslime",
                "HP": 3,
                "MP": 3,
                "Att": 1,
                "Def": 3,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1410,
                "MaxMP": 490,
                "MaxAtt": 350,
                "MaxDef": 570,
                "MaxAgi": 420,
                "MaxWis": 660,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 555,
                "FamilyId": 5,
                "RankId": 6,
                "Number": 346,
                "Name": "King Foo Dog",
                "JapaneseName": "ヘルシーサー",
                "FrenchName": "Chienfernal enragé",
                "Identifier": "king-foo-dog",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1350,
                "MaxMP": 400,
                "MaxAtt": 600,
                "MaxDef": 450,
                "MaxAgi": 460,
                "MaxWis": 530,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 564,
                "FamilyId": 2,
                "RankId": 7,
                "Number": 120,
                "Name": "King Hydra",
                "JapaneseName": "キングヒドラ",
                "FrenchName": "Reine hydre",
                "Identifier": "king-hydra",
                "HP": 4,
                "MP": 1,
                "Att": 2,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1420,
                "MaxMP": 290,
                "MaxAtt": 520,
                "MaxDef": 530,
                "MaxAgi": 500,
                "MaxWis": 360,
                "Trivia": null,
                "EggTypeId": 4,
                "Notes": null
              },
              {
                "MonsterId": 340,
                "FamilyId": 1,
                "RankId": 6,
                "Number": 50,
                "Name": "King Jester Slime",
                "JapaneseName": "キングジョーカー",
                "FrenchName": "Roi Slurpitre",
                "Identifier": "king-jester-slime",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 4,
                "Wis": 4,
                "MaxHP": 1270,
                "MaxMP": 510,
                "MaxAtt": 530,
                "MaxDef": 430,
                "MaxAgi": 570,
                "MaxWis": 680,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 186,
                "FamilyId": 7,
                "RankId": 2,
                "Number": 447,
                "Name": "King Kelp",
                "JapaneseName": "わかめ王子",
                "FrenchName": "Royalgue",
                "Identifier": "king-kelp",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1260,
                "MaxMP": 540,
                "MaxAtt": 580,
                "MaxDef": 520,
                "MaxAgi": 500,
                "MaxWis": 640,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 345,
                "FamilyId": 1,
                "RankId": 6,
                "Number": 55,
                "Name": "King Slick Slime",
                "JapaneseName": "タールキング",
                "FrenchName": "Roi gluant de poix",
                "Identifier": "king-slick-slime",
                "HP": 4,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1430,
                "MaxMP": 370,
                "MaxAtt": 470,
                "MaxDef": 460,
                "MaxAgi": 400,
                "MaxWis": 610,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 324,
                "FamilyId": 1,
                "RankId": 4,
                "Number": 31,
                "Name": "King Slime",
                "JapaneseName": "キングスライム",
                "FrenchName": "Roi gluant",
                "Identifier": "king-slime",
                "HP": 3,
                "MP": 2,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1410,
                "MaxMP": 350,
                "MaxAtt": 490,
                "MaxDef": 550,
                "MaxAgi": 370,
                "MaxWis": 640,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 399,
                "FamilyId": 3,
                "RankId": 5,
                "Number": 184,
                "Name": "King Squid",
                "JapaneseName": "だいおうイカ",
                "FrenchName": "Calamaroi",
                "Identifier": "king-squid",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1420,
                "MaxMP": 300,
                "MaxAtt": 610,
                "MaxDef": 460,
                "MaxAgi": 490,
                "MaxWis": 260,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 474,
                "FamilyId": 6,
                "RankId": 4,
                "Number": 388,
                "Name": "Kisser",
                "JapaneseName": "ブチュチュンパ",
                "FrenchName": "Lèchebave",
                "Identifier": "kisser",
                "HP": 3,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1370,
                "MaxMP": 410,
                "MaxAtt": 440,
                "MaxDef": 380,
                "MaxAgi": 510,
                "MaxWis": 730,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 499,
                "FamilyId": 6,
                "RankId": 7,
                "Number": 420,
                "Name": "Knight Abhorrent",
                "JapaneseName": "しにがみのきし",
                "FrenchName": "Chevalier atterrant",
                "Identifier": "knight-abhorrent",
                "HP": 4,
                "MP": 1,
                "Att": 3,
                "Def": 4,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 280,
                "MaxAtt": 580,
                "MaxDef": 640,
                "MaxAgi": 480,
                "MaxWis": 380,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 478,
                "FamilyId": 6,
                "RankId": 4,
                "Number": 392,
                "Name": "Knight Errant",
                "JapaneseName": "よろいのきし",
                "FrenchName": "Chevalier errant",
                "Identifier": "knight-errant",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 4,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1360,
                "MaxMP": 350,
                "MaxAtt": 520,
                "MaxDef": 600,
                "MaxAgi": 470,
                "MaxWis": 530,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 187,
                "FamilyId": 2,
                "RankId": 1,
                "Number": 66,
                "Name": "Komodo",
                "JapaneseName": "コドラ",
                "FrenchName": "Komodor",
                "Identifier": "komodo",
                "HP": 1,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 1,
                "MaxHP": 1360,
                "MaxMP": 310,
                "MaxAtt": 640,
                "MaxDef": 480,
                "MaxAgi": 560,
                "MaxWis": 270,
                "Trivia": "Nippy little dragons who have learned to stand on their highly-developed hind legs. At full pelt, they can outpace a racehorse, but haven't yet mastered the subtle art of slowing down.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 535,
                "FamilyId": 8,
                "RankId": 7,
                "Number": 499,
                "Name": "Krystalinda",
                "JapaneseName": "リーズレット",
                "FrenchName": "Krystalinda",
                "Identifier": "krystalinda",
                "HP": 3,
                "MP": 4,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 5,
                "MaxHP": 1280,
                "MaxMP": 560,
                "MaxAtt": 490,
                "MaxDef": 450,
                "MaxAgi": 510,
                "MaxWis": 770,
                "Trivia": null,
                "EggTypeId": 4,
                "Notes": null
              },
              {
                "MonsterId": 188,
                "FamilyId": 5,
                "RankId": 1,
                "Number": 288,
                "Name": "Lampling",
                "JapaneseName": "ランタンこぞう",
                "FrenchName": "Lampiste",
                "Identifier": "lampling",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 460,
                "MaxAtt": 520,
                "MaxDef": 590,
                "MaxAgi": 430,
                "MaxWis": 510,
                "Trivia": "These sparky spirits inhabit lanterns that have been discarded by their owners. They like to terrify unfortunate adventurers who tramp their terrain at night.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 189,
                "FamilyId": 3,
                "RankId": 2,
                "Number": 156,
                "Name": "Leafy Larrikin",
                "JapaneseName": "もみじこぞう",
                "FrenchName": "Foufolia",
                "Identifier": "leafy-larrikin",
                "HP": 1,
                "MP": 4,
                "Att": 2,
                "Def": 1,
                "Agi": 3,
                "Wis": 1,
                "MaxHP": 1350,
                "MaxMP": 660,
                "MaxAtt": 520,
                "MaxDef": 330,
                "MaxAgi": 560,
                "MaxWis": 350,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 190,
                "FamilyId": 6,
                "RankId": 1,
                "Number": 354,
                "Name": "Leery Lout",
                "JapaneseName": "シールドこぞう",
                "FrenchName": "Bouclieux",
                "Identifier": "leery-lout",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 340,
                "MaxAtt": 550,
                "MaxDef": 670,
                "MaxAgi": 450,
                "MaxWis": 490,
                "Trivia": "These shy scoundrels dish out damage from behind their smirking shields, which are precious family heirlooms, passed down from father to son.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 363,
                "FamilyId": 2,
                "RankId": 5,
                "Number": 102,
                "Name": "Liege Lizard",
                "JapaneseName": "キングリザード",
                "FrenchName": "Lézard suzerain",
                "Identifier": "liege-lizard",
                "HP": 3,
                "MP": 1,
                "Att": 4,
                "Def": 1,
                "Agi": 3,
                "Wis": 1,
                "MaxHP": 1410,
                "MaxMP": 280,
                "MaxAtt": 680,
                "MaxDef": 280,
                "MaxAgi": 510,
                "MaxWis": 320,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 498,
                "FamilyId": 6,
                "RankId": 7,
                "Number": 419,
                "Name": "Lieutenant Goreham-Hogg",
                "JapaneseName": "ゴレオン将軍",
                "FrenchName": "Général Mac Assin",
                "Identifier": "lieutenant-goreham-hogg",
                "HP": 4,
                "MP": 1,
                "Att": 4,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1400,
                "MaxMP": 280,
                "MaxAtt": 660,
                "MaxDef": 550,
                "MaxAgi": 410,
                "MaxWis": 330,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 496,
                "FamilyId": 6,
                "RankId": 7,
                "Number": 417,
                "Name": "Lieutenant Goresby-Purrvis",
                "JapaneseName": "ギュメイ将軍",
                "FrenchName": "Général Mac Léo",
                "Identifier": "lieutenant-goresby-purrvis",
                "HP": 3,
                "MP": 3,
                "Att": 4,
                "Def": 2,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1280,
                "MaxMP": 380,
                "MaxAtt": 710,
                "MaxDef": 360,
                "MaxAgi": 580,
                "MaxWis": 460,
                "Trivia": null,
                "EggTypeId": 4,
                "Notes": null
              },
              {
                "MonsterId": 497,
                "FamilyId": 6,
                "RankId": 7,
                "Number": 418,
                "Name": "Lieutenant Hootingham-Gore",
                "JapaneseName": "ゲルニック将軍",
                "FrenchName": "Général Mac Hulotte",
                "Identifier": "lieutenant-hootingham-gore",
                "HP": 3,
                "MP": 3,
                "Att": 1,
                "Def": 3,
                "Agi": 4,
                "Wis": 4,
                "MaxHP": 1320,
                "MaxMP": 490,
                "MaxAtt": 390,
                "MaxDef": 530,
                "MaxAgi": 560,
                "MaxWis": 700,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 191,
                "FamilyId": 6,
                "RankId": 1,
                "Number": 361,
                "Name": "Lips",
                "JapaneseName": "リップス",
                "FrenchName": "Bisebave",
                "Identifier": "lips",
                "HP": 2,
                "MP": 4,
                "Att": 1,
                "Def": 2,
                "Agi": 1,
                "Wis": 1,
                "MaxHP": 1420,
                "MaxMP": 630,
                "MaxAtt": 490,
                "MaxDef": 510,
                "MaxAgi": 370,
                "MaxWis": 360,
                "Trivia": "Who could resist that king-sized kisser? Protective of their prime assets, you won't catch one of these full-lipped fiends without their trusty lip balm.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 338,
                "FamilyId": 1,
                "RankId": 5,
                "Number": 47,
                "Name": "Liquid Metal Slime",
                "JapaneseName": "はぐれメタル",
                "FrenchName": "Gluant de mercure",
                "Identifier": "liquid-metal-slime",
                "HP": 1,
                "MP": 4,
                "Att": 2,
                "Def": 5,
                "Agi": 5,
                "Wis": 4,
                "MaxHP": 277,
                "MaxMP": 560,
                "MaxAtt": 550,
                "MaxDef": 1200,
                "MaxAgi": 1000,
                "MaxWis": 720,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 453,
                "FamilyId": 5,
                "RankId": 5,
                "Number": 325,
                "Name": "Living Statue",
                "JapaneseName": "うごくせきぞう",
                "FrenchName": "Statue vivante",
                "Identifier": "living-statue",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 290,
                "MaxAtt": 580,
                "MaxDef": 680,
                "MaxAgi": 420,
                "MaxWis": 450,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 628,
                "FamilyId": 2,
                "RankId": 9,
                "Number": 134,
                "Name": "Lord of the Dragovians",
                "JapaneseName": "竜神王",
                "FrenchName": "Seigneur des dragoviens",
                "Identifier": "lord-of-the-dragovians",
                "HP": 5,
                "MP": 2,
                "Att": 4,
                "Def": 5,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 280,
                "MaxAtt": 630,
                "MaxDef": 650,
                "MaxAgi": 480,
                "MaxWis": 390,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 479,
                "FamilyId": 6,
                "RankId": 4,
                "Number": 393,
                "Name": "Low Djinks",
                "JapaneseName": "ランプのまじん",
                "FrenchName": "Cumulogénie",
                "Identifier": "low-djinks",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 1,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1390,
                "MaxMP": 360,
                "MaxAtt": 610,
                "MaxDef": 340,
                "MaxAgi": 460,
                "MaxWis": 500,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 192,
                "FamilyId": 2,
                "RankId": 3,
                "Number": 89,
                "Name": "Lumbering Lizard",
                "JapaneseName": "フォレストドラゴ",
                "FrenchName": "Sylvosaure",
                "Identifier": "lumbering-lizard",
                "HP": 2,
                "MP": 1,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1410,
                "MaxMP": 310,
                "MaxAtt": 570,
                "MaxDef": 610,
                "MaxAgi": 385,
                "MaxWis": 430,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 440,
                "FamilyId": 5,
                "RankId": 3,
                "Number": 306,
                "Name": "Luminous Lampling",
                "JapaneseName": "クリオネオン",
                "FrenchName": "Flammage",
                "Identifier": "luminous-lampling",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 4,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1320,
                "MaxMP": 430,
                "MaxAtt": 520,
                "MaxDef": 630,
                "MaxAgi": 450,
                "MaxWis": 620,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 283,
                "FamilyId": 6,
                "RankId": 3,
                "Number": 375,
                "Name": "Lump Shaman",
                "JapaneseName": "きめんどうし",
                "FrenchName": "Magimol",
                "Identifier": "lump-shaman",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1350,
                "MaxMP": 490,
                "MaxAtt": 470,
                "MaxDef": 460,
                "MaxAgi": 460,
                "MaxWis": 690,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 193,
                "FamilyId": 6,
                "RankId": 1,
                "Number": 356,
                "Name": "Lump Wizard",
                "JapaneseName": "ドルイド",
                "FrenchName": "Sorcimol",
                "Identifier": "lump-wizard",
                "HP": 1,
                "MP": 3,
                "Att": 1,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1320,
                "MaxMP": 490,
                "MaxAtt": 410,
                "MaxDef": 590,
                "MaxAgi": 520,
                "MaxWis": 680,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 194,
                "FamilyId": 6,
                "RankId": 1,
                "Number": 359,
                "Name": "Lunatick",
                "JapaneseName": "メーダ",
                "FrenchName": "Luna-tique",
                "Identifier": "lunatick",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 1,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1390,
                "MaxMP": 440,
                "MaxAtt": 530,
                "MaxDef": 350,
                "MaxAgi": 460,
                "MaxWis": 570,
                "Trivia": "These curious monsters' enormous eyeballs afford them excellent vision, even in absolute darkness. Once they set their sights on their prey, they will not give up until they wrap their tentacles around it.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 430,
                "FamilyId": 4,
                "RankId": 5,
                "Number": 260,
                "Name": "Luneyetic",
                "JapaneseName": "ムーンフェイス",
                "FrenchName": "Endœil",
                "Identifier": "luneyetic",
                "HP": 3,
                "MP": 1,
                "Att": 1,
                "Def": 3,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1390,
                "MaxMP": 300,
                "MaxAtt": 420,
                "MaxDef": 590,
                "MaxAgi": 500,
                "MaxWis": 610,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 613,
                "FamilyId": 4,
                "RankId": 7,
                "Number": 276,
                "Name": "Macho Picchu",
                "JapaneseName": "ネンガル",
                "FrenchName": "Macho piccu",
                "Identifier": "macho-picchu",
                "HP": 3,
                "MP": 2,
                "Att": 5,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 320,
                "MaxAtt": 740,
                "MaxDef": 330,
                "MaxAgi": 500,
                "MaxWis": 370,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 195,
                "FamilyId": 3,
                "RankId": 1,
                "Number": 141,
                "Name": "Mad Mollusk",
                "JapaneseName": "テールイーター",
                "FrenchName": "Dingopode",
                "Identifier": "mad-mollusk",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 1,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1400,
                "MaxMP": 530,
                "MaxAtt": 580,
                "MaxDef": 360,
                "MaxAgi": 410,
                "MaxWis": 430,
                "Trivia": "These monsters have two mouths, one at each end. The one at the front is a strict vegetarian, while the one on the tail is meat mad.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 452,
                "FamilyId": 5,
                "RankId": 4,
                "Number": 324,
                "Name": "Magmalice",
                "JapaneseName": "ようがんまじん",
                "FrenchName": "Magmasse",
                "Identifier": "magmalice",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1350,
                "MaxMP": 370,
                "MaxAtt": 580,
                "MaxDef": 530,
                "MaxAgi": 450,
                "MaxWis": 540,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 536,
                "FamilyId": 8,
                "RankId": 8,
                "Number": 503,
                "Name": "Malroth",
                "JapaneseName": "シドー",
                "FrenchName": "Malroth",
                "Identifier": "malroth",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 5,
                "MaxHP": 1300,
                "MaxMP": 470,
                "MaxAtt": 560,
                "MaxDef": 500,
                "MaxAgi": 410,
                "MaxWis": 790,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 299,
                "FamilyId": 2,
                "RankId": 3,
                "Number": 90,
                "Name": "Mandrake Major",
                "JapaneseName": "リザードマン",
                "FrenchName": "Caporal mandragor",
                "Identifier": "mandrake-major",
                "HP": 2,
                "MP": 1,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1350,
                "MaxMP": 330,
                "MaxAtt": 570,
                "MaxDef": 510,
                "MaxAgi": 470,
                "MaxWis": 580,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 370,
                "FamilyId": 2,
                "RankId": 6,
                "Number": 111,
                "Name": "Mandrake Marshal",
                "JapaneseName": "シュプリンガー",
                "FrenchName": "Général mandragor",
                "Identifier": "mandrake-marshal",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 390,
                "MaxAtt": 580,
                "MaxDef": 530,
                "MaxAgi": 490,
                "MaxWis": 480,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 391,
                "FamilyId": 3,
                "RankId": 4,
                "Number": 174,
                "Name": "Mangleclaw",
                "JapaneseName": "スノーグリフォン",
                "FrenchName": "Serratoès",
                "Identifier": "mangleclaw",
                "HP": 2,
                "MP": 4,
                "Att": 2,
                "Def": 1,
                "Agi": 4,
                "Wis": 3,
                "MaxHP": 1320,
                "MaxMP": 560,
                "MaxAtt": 520,
                "MaxDef": 270,
                "MaxAgi": 580,
                "MaxWis": 590,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 425,
                "FamilyId": 4,
                "RankId": 5,
                "Number": 254,
                "Name": "Maniacal Mole",
                "JapaneseName": "キラーピッケル",
                "FrenchName": "Taupe-toc",
                "Identifier": "maniacal-mole",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 3,
                "Agi": 4,
                "Wis": 1,
                "MaxHP": 1360,
                "MaxMP": 300,
                "MaxAtt": 590,
                "MaxDef": 500,
                "MaxAgi": 580,
                "MaxWis": 320,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 635,
                "FamilyId": 4,
                "RankId": 7,
                "Number": 272,
                "Name": "Marquis De Leon",
                "JapaneseName": "キングレオ",
                "FrenchName": "Lord Lionel",
                "Identifier": "marquis-de-leon",
                "HP": 3,
                "MP": 2,
                "Att": 2,
                "Def": 4,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1360,
                "MaxMP": 320,
                "MaxAtt": 520,
                "MaxDef": 560,
                "MaxAgi": 450,
                "MaxWis": 640,
                "Trivia": null,
                "EggTypeId": 5,
                "Notes": "Only available in the post-game."
              },
              {
                "MonsterId": 622,
                "FamilyId": 7,
                "RankId": 5,
                "Number": 479,
                "Name": "Marrow Escapee",
                "JapaneseName": "ボーンプリズナー",
                "FrenchName": "Désosseur",
                "Identifier": "marrow-escapee",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1420,
                "MaxMP": 300,
                "MaxAtt": 600,
                "MaxDef": 470,
                "MaxAgi": 420,
                "MaxWis": 410,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 57,
                "FamilyId": 5,
                "RankId": 7,
                "Number": null,
                "Name": "Material Family (A)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "material-a",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 50,
                "FamilyId": 5,
                "RankId": 10,
                "Number": null,
                "Name": "Material Family (Any)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "material-any",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 56,
                "FamilyId": 5,
                "RankId": 6,
                "Number": null,
                "Name": "Material Family (B)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "material-b",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 55,
                "FamilyId": 5,
                "RankId": 5,
                "Number": null,
                "Name": "Material Family (C)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "material-c",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 54,
                "FamilyId": 5,
                "RankId": 4,
                "Number": null,
                "Name": "Material Family (D)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "material-d",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 53,
                "FamilyId": 5,
                "RankId": 3,
                "Number": null,
                "Name": "Material Family (E)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "material-e",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 52,
                "FamilyId": 5,
                "RankId": 2,
                "Number": null,
                "Name": "Material Family (F)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "material-f",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 51,
                "FamilyId": 5,
                "RankId": 1,
                "Number": null,
                "Name": "Material Family (G)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "material-g",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 58,
                "FamilyId": 5,
                "RankId": 8,
                "Number": null,
                "Name": "Material Family (S)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "material-s",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 59,
                "FamilyId": 5,
                "RankId": 9,
                "Number": null,
                "Name": "Material Family (X)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "material-x",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 196,
                "FamilyId": 5,
                "RankId": 1,
                "Number": 287,
                "Name": "Mecha-Mynah",
                "JapaneseName": "メタッピー",
                "FrenchName": "Rouage-gorge",
                "Identifier": "mecha-mynah",
                "HP": 1,
                "MP": 3,
                "Att": 1,
                "Def": 4,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1390,
                "MaxMP": 490,
                "MaxAtt": 470,
                "MaxDef": 730,
                "MaxAgi": 410,
                "MaxWis": 360,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 554,
                "FamilyId": 2,
                "RankId": 7,
                "Number": 126,
                "Name": "Mechan-o'-Wyrm",
                "JapaneseName": "メカバーン",
                "FrenchName": "Mécadragon",
                "Identifier": "mechan-o-wyrm",
                "HP": 4,
                "MP": 1,
                "Att": 3,
                "Def": 5,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1390,
                "MaxMP": 290,
                "MaxAtt": 580,
                "MaxDef": 690,
                "MaxAgi": 390,
                "MaxWis": 420,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 197,
                "FamilyId": 4,
                "RankId": 3,
                "Number": 234,
                "Name": "Meowgician",
                "JapaneseName": "ねこまどう",
                "FrenchName": "Miaougicien",
                "Identifier": "meowgician",
                "HP": 2,
                "MP": 3,
                "Att": 1,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1410,
                "MaxMP": 490,
                "MaxAtt": 350,
                "MaxDef": 390,
                "MaxAgi": 520,
                "MaxWis": 640,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 198,
                "FamilyId": 6,
                "RankId": 2,
                "Number": 372,
                "Name": "Merman",
                "JapaneseName": "マーマン",
                "FrenchName": "Sirénien",
                "Identifier": "merman",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 360,
                "MaxAtt": 570,
                "MaxDef": 600,
                "MaxAgi": 520,
                "MaxWis": 400,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 360,
                "FamilyId": 2,
                "RankId": 4,
                "Number": 98,
                "Name": "Metal Dragon",
                "JapaneseName": "メタルドラゴン",
                "FrenchName": "Dragon de métal",
                "Identifier": "metal-dragon",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 370,
                "MaxAtt": 560,
                "MaxDef": 640,
                "MaxAgi": 450,
                "MaxWis": 470,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 348,
                "FamilyId": 1,
                "RankId": 6,
                "Number": 58,
                "Name": "Metal King Slime",
                "JapaneseName": "メタルキング",
                "FrenchName": "Roi gluant de métal",
                "Identifier": "metal-king-slime",
                "HP": 1,
                "MP": 3,
                "Att": 1,
                "Def": 5,
                "Agi": 5,
                "Wis": 2,
                "MaxHP": 297,
                "MaxMP": 510,
                "MaxAtt": 380,
                "MaxDef": 1200,
                "MaxAgi": 1200,
                "MaxWis": 470,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 411,
                "FamilyId": 3,
                "RankId": 7,
                "Number": 201,
                "Name": "Metal Scorpion",
                "JapaneseName": "メタルスコーピオン",
                "FrenchName": "Scorpion d'assaut",
                "Identifier": "metal-scorpion",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 5,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1290,
                "MaxMP": 300,
                "MaxAtt": 610,
                "MaxDef": 680,
                "MaxAgi": 540,
                "MaxWis": 460,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 323,
                "FamilyId": 1,
                "RankId": 3,
                "Number": 29,
                "Name": "Metal Slime",
                "JapaneseName": "メタルスライム",
                "FrenchName": "Gluant de métal",
                "Identifier": "metal-slime",
                "HP": 1,
                "MP": 4,
                "Att": 3,
                "Def": 5,
                "Agi": 5,
                "Wis": 3,
                "MaxHP": 247,
                "MaxMP": 660,
                "MaxAtt": 610,
                "MaxDef": 1200,
                "MaxAgi": 1110,
                "MaxWis": 640,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 339,
                "FamilyId": 1,
                "RankId": 5,
                "Number": 49,
                "Name": "Metal Slime Knight",
                "JapaneseName": "メタルライダー",
                "FrenchName": "Monte-gluant de métal",
                "Identifier": "metal-slime-knight",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 4,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 300,
                "MaxAtt": 590,
                "MaxDef": 620,
                "MaxAgi": 500,
                "MaxWis": 400,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 302,
                "FamilyId": 5,
                "RankId": 5,
                "Number": 333,
                "Name": "Mimic",
                "JapaneseName": "ミミック",
                "FrenchName": "Imitapeur",
                "Identifier": "mimic",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1310,
                "MaxMP": 360,
                "MaxAtt": 610,
                "MaxDef": 590,
                "MaxAgi": 520,
                "MaxWis": 450,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 548,
                "FamilyId": 5,
                "RankId": 4,
                "Number": 526,
                "Name": "Mimic with Cheese",
                "JapaneseName": "バーガーミミック",
                "FrenchName": null,
                "Identifier": "mimic-with-cheese",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1310,
                "MaxMP": 360,
                "MaxAtt": 610,
                "MaxDef": 590,
                "MaxAgi": 520,
                "MaxWis": 450,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 477,
                "FamilyId": 6,
                "RankId": 4,
                "Number": 391,
                "Name": "Minidemon",
                "JapaneseName": "ミニデーモン",
                "FrenchName": "Mini démon",
                "Identifier": "minidemon",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1300,
                "MaxMP": 490,
                "MaxAtt": 480,
                "MaxDef": 470,
                "MaxAgi": 550,
                "MaxWis": 680,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 199,
                "FamilyId": 4,
                "RankId": 1,
                "Number": 206,
                "Name": "Mischievous Mole",
                "JapaneseName": "いたずらもぐら",
                "FrenchName": "Pataupe",
                "Identifier": "mischievous-mole",
                "HP": 1,
                "MP": 1,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1330,
                "MaxMP": 300,
                "MaxAtt": 630,
                "MaxDef": 580,
                "MaxAgi": 520,
                "MaxWis": 400,
                "Trivia": "These tunnelling tykes traditionally loved to play pranks, but these days tend to keep their heads down and focus on digging.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 553,
                "FamilyId": 4,
                "RankId": 4,
                "Number": 240,
                "Name": "Missing Lynx",
                "JapaneseName": "ウイングタイガー",
                "FrenchName": "Ailéopard",
                "Identifier": "missing-lynx",
                "HP": 2,
                "MP": 1,
                "Att": 2,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 290,
                "MaxAtt": 550,
                "MaxDef": 510,
                "MaxAgi": 570,
                "MaxWis": 420,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 200,
                "FamilyId": 3,
                "RankId": 2,
                "Number": 153,
                "Name": "Mitey Oak",
                "JapaneseName": "どんぐりベビー",
                "FrenchName": "Chênapan",
                "Identifier": "mitey-oak",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 1,
                "Wis": 2,
                "MaxHP": 1410,
                "MaxMP": 440,
                "MaxAtt": 590,
                "MaxDef": 530,
                "MaxAgi": 350,
                "MaxWis": 410,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 551,
                "FamilyId": 4,
                "RankId": 6,
                "Number": 263,
                "Name": "Mogus",
                "JapaneseName": "ダークペルシャ",
                "FrenchName": "Chacromancien",
                "Identifier": "mogus",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1290,
                "MaxMP": 520,
                "MaxAtt": 500,
                "MaxDef": 510,
                "MaxAgi": 510,
                "MaxWis": 690,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 434,
                "FamilyId": 4,
                "RankId": 6,
                "Number": 269,
                "Name": "Mohawker",
                "JapaneseName": "モヒカント",
                "FrenchName": "Sangliogre",
                "Identifier": "mohawker",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1390,
                "MaxMP": 300,
                "MaxAtt": 560,
                "MaxDef": 500,
                "MaxAgi": 500,
                "MaxWis": 420,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 201,
                "FamilyId": 7,
                "RankId": 2,
                "Number": 443,
                "Name": "Monolog",
                "JapaneseName": "ふゆうじゅ",
                "FrenchName": "Embûcheur",
                "Identifier": "monolog",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 1,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1440,
                "MaxMP": 430,
                "MaxAtt": 580,
                "MaxDef": 340,
                "MaxAgi": 390,
                "MaxWis": 430,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 549,
                "FamilyId": 6,
                "RankId": 5,
                "Number": 394,
                "Name": "Moosifer",
                "JapaneseName": "アンクルホーン",
                "FrenchName": "Belzébik",
                "Identifier": "moosifer",
                "HP": 3,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1390,
                "MaxMP": 330,
                "MaxAtt": 540,
                "MaxDef": 490,
                "MaxAgi": 420,
                "MaxWis": 600,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 539,
                "FamilyId": 8,
                "RankId": 8,
                "Number": 506,
                "Name": "Mordegon, Lord of Shadows",
                "JapaneseName": "大魔王ウルノーガ",
                "FrenchName": "Mortégor le seigneur des Ombres",
                "Identifier": "mordegon-lord-of-shadows",
                "HP": 4,
                "MP": 3,
                "Att": 5,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1330,
                "MaxMP": 380,
                "MaxAtt": 720,
                "MaxDef": 420,
                "MaxAgi": 420,
                "MaxWis": 500,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 284,
                "FamilyId": 7,
                "RankId": 3,
                "Number": 456,
                "Name": "Morphean Mushroom",
                "JapaneseName": "マタンゴ",
                "FrenchName": "Champitox",
                "Identifier": "morphean-mushroom",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 530,
                "MaxAtt": 500,
                "MaxDef": 510,
                "MaxAgi": 470,
                "MaxWis": 480,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 541,
                "FamilyId": 8,
                "RankId": 8,
                "Number": 508,
                "Name": "Mortamor",
                "JapaneseName": "デスタムーア",
                "FrenchName": "Mortamor",
                "Identifier": "mortamor",
                "HP": 3,
                "MP": 4,
                "Att": 3,
                "Def": 3,
                "Agi": 4,
                "Wis": 5,
                "MaxHP": 1230,
                "MaxMP": 500,
                "MaxAtt": 580,
                "MaxDef": 500,
                "MaxAgi": 530,
                "MaxWis": 760,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 388,
                "FamilyId": 3,
                "RankId": 4,
                "Number": 171,
                "Name": "Mortoad",
                "JapaneseName": "ガマキャノン",
                "FrenchName": "Crapouillot",
                "Identifier": "mortoad",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1330,
                "MaxMP": 460,
                "MaxAtt": 550,
                "MaxDef": 530,
                "MaxAgi": 500,
                "MaxWis": 490,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 641,
                "FamilyId": 1,
                "RankId": 5,
                "Number": 48,
                "Name": "Mottle She-Slime",
                "JapaneseName": "ぶちスライムベス",
                "FrenchName": "Gluante mouchetée",
                "Identifier": "mottle-she-slime",
                "HP": 3,
                "MP": 3,
                "Att": 1,
                "Def": 1,
                "Agi": 4,
                "Wis": 1,
                "MaxHP": 1460,
                "MaxMP": 460,
                "MaxAtt": 410,
                "MaxDef": 270,
                "MaxAgi": 600,
                "MaxWis": 310,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 202,
                "FamilyId": 1,
                "RankId": 2,
                "Number": 19,
                "Name": "Mottle Slime",
                "JapaneseName": "ぶちスライム",
                "FrenchName": "Gluant moucheté",
                "Identifier": "mottle-slime",
                "HP": 2,
                "MP": 3,
                "Att": 1,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1420,
                "MaxMP": 460,
                "MaxAtt": 460,
                "MaxDef": 450,
                "MaxAgi": 510,
                "MaxWis": 370,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 275,
                "FamilyId": 1,
                "RankId": 3,
                "Number": 28,
                "Name": "Mouldy Slime",
                "JapaneseName": "ぬかどこスライム",
                "FrenchName": "Gluant moisi",
                "Identifier": "mouldy-slime",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1390,
                "MaxMP": 490,
                "MaxAtt": 520,
                "MaxDef": 470,
                "MaxAgi": 410,
                "MaxWis": 520,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 203,
                "FamilyId": 4,
                "RankId": 1,
                "Number": 215,
                "Name": "Mouseflap",
                "JapaneseName": "みみとびねずみ",
                "FrenchName": "Chauve-sourat",
                "Identifier": "mouseflap",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 1,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 360,
                "MaxAtt": 590,
                "MaxDef": 370,
                "MaxAgi": 570,
                "MaxWis": 410,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 205,
                "FamilyId": 5,
                "RankId": 1,
                "Number": 285,
                "Name": "Mud Mannequin",
                "JapaneseName": "どろにんぎょう",
                "FrenchName": "Pantin de boue",
                "Identifier": "mud-mannequin",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1370,
                "MaxMP": 460,
                "MaxAtt": 610,
                "MaxDef": 520,
                "MaxAgi": 480,
                "MaxWis": 260,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 204,
                "FamilyId": 7,
                "RankId": 2,
                "Number": 444,
                "Name": "Muddy Hand",
                "JapaneseName": "マドハンド",
                "FrenchName": "Main de boue",
                "Identifier": "muddy-hand",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1420,
                "MaxMP": 550,
                "MaxAtt": 540,
                "MaxDef": 400,
                "MaxAgi": 410,
                "MaxWis": 370,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 206,
                "FamilyId": 5,
                "RankId": 2,
                "Number": 296,
                "Name": "Mudraker",
                "JapaneseName": "ドロヌーバ",
                "FrenchName": "Fangeux",
                "Identifier": "mudraker",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 1,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 530,
                "MaxAtt": 600,
                "MaxDef": 530,
                "MaxAgi": 310,
                "MaxWis": 540,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 207,
                "FamilyId": 7,
                "RankId": 2,
                "Number": 445,
                "Name": "Mummy Boy",
                "JapaneseName": "ミイラおとこ",
                "FrenchName": "Momignon",
                "Identifier": "mummy-boy",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1380,
                "MaxMP": 420,
                "MaxAtt": 580,
                "MaxDef": 560,
                "MaxAgi": 450,
                "MaxWis": 340,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 544,
                "FamilyId": 8,
                "RankId": 8,
                "Number": 515,
                "Name": "Murdaw",
                "JapaneseName": "ムドー",
                "FrenchName": "Meurtor",
                "Identifier": "murdaw",
                "HP": 4,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1350,
                "MaxMP": 410,
                "MaxAtt": 470,
                "MaxDef": 460,
                "MaxAgi": 510,
                "MaxWis": 670,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 208,
                "FamilyId": 4,
                "RankId": 2,
                "Number": 226,
                "Name": "Napir",
                "JapaneseName": "ゆめにゅうどう",
                "FrenchName": "Taiepir",
                "Identifier": "napir",
                "HP": 2,
                "MP": 3,
                "Att": 1,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1390,
                "MaxMP": 460,
                "MaxAtt": 460,
                "MaxDef": 400,
                "MaxAgi": 480,
                "MaxWis": 600,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 209,
                "FamilyId": 2,
                "RankId": 1,
                "Number": 64,
                "Name": "Nardragon",
                "JapaneseName": "いっかく竜",
                "FrenchName": "Dracorne",
                "Identifier": "nardragon",
                "HP": 1,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1410,
                "MaxMP": 280,
                "MaxAtt": 640,
                "MaxDef": 530,
                "MaxAgi": 450,
                "MaxWis": 270,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 37,
                "FamilyId": 3,
                "RankId": 7,
                "Number": null,
                "Name": "Nature Family (A)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "nature-a",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 30,
                "FamilyId": 3,
                "RankId": 10,
                "Number": null,
                "Name": "Nature Family (Any)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "nature-any",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 36,
                "FamilyId": 3,
                "RankId": 6,
                "Number": null,
                "Name": "Nature Family (B)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "nature-b",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 35,
                "FamilyId": 3,
                "RankId": 5,
                "Number": null,
                "Name": "Nature Family (C)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "nature-c",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 34,
                "FamilyId": 3,
                "RankId": 4,
                "Number": null,
                "Name": "Nature Family (D)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "nature-d",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 33,
                "FamilyId": 3,
                "RankId": 3,
                "Number": null,
                "Name": "Nature Family (E)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "nature-e",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 32,
                "FamilyId": 3,
                "RankId": 2,
                "Number": null,
                "Name": "Nature Family (F)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "nature-f",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 31,
                "FamilyId": 3,
                "RankId": 1,
                "Number": null,
                "Name": "Nature Family (G)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "nature-g",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 38,
                "FamilyId": 3,
                "RankId": 8,
                "Number": null,
                "Name": "Nature Family (S)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "nature-s",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 39,
                "FamilyId": 3,
                "RankId": 9,
                "Number": null,
                "Name": "Nature Family (X)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "nature-x",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 597,
                "FamilyId": 5,
                "RankId": 6,
                "Number": 344,
                "Name": "Ne'er-Do-Well",
                "JapaneseName": "デスホール",
                "FrenchName": "Puissanfond",
                "Identifier": "neer-do-well",
                "HP": 3,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1410,
                "MaxMP": 330,
                "MaxAtt": 510,
                "MaxDef": 470,
                "MaxAgi": 440,
                "MaxWis": 560,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 545,
                "FamilyId": 8,
                "RankId": 8,
                "Number": 516,
                "Name": "Nelgel the Netherfiend",
                "JapaneseName": "冥獣王ネルゲル",
                "FrenchName": "Infernal Nelgel",
                "Identifier": "nelgel-the-netherfiend",
                "HP": 3,
                "MP": 1,
                "Att": 4,
                "Def": 4,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1260,
                "MaxMP": 280,
                "MaxAtt": 680,
                "MaxDef": 570,
                "MaxAgi": 510,
                "MaxWis": 630,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 588,
                "FamilyId": 6,
                "RankId": 6,
                "Number": 408,
                "Name": "Night Clubber",
                "JapaneseName": "おにこんぼう",
                "FrenchName": "Bastonnier",
                "Identifier": "night-clubber",
                "HP": 3,
                "MP": 1,
                "Att": 4,
                "Def": 4,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1370,
                "MaxMP": 280,
                "MaxAtt": 700,
                "MaxDef": 630,
                "MaxAgi": 430,
                "MaxWis": 250,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 574,
                "FamilyId": 4,
                "RankId": 4,
                "Number": 249,
                "Name": "Night Emperor",
                "JapaneseName": "よるのていおう",
                "FrenchName": "Empreur nocturne",
                "Identifier": "night-emperor",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 430,
                "MaxAtt": 580,
                "MaxDef": 510,
                "MaxAgi": 430,
                "MaxWis": 500,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 612,
                "FamilyId": 7,
                "RankId": 7,
                "Number": 492,
                "Name": "Night Knight",
                "JapaneseName": "ナイトキング",
                "FrenchName": "Seigneur terreur",
                "Identifier": "night-knight",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1330,
                "MaxMP": 350,
                "MaxAtt": 600,
                "MaxDef": 560,
                "MaxAgi": 440,
                "MaxWis": 590,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 510,
                "FamilyId": 7,
                "RankId": 4,
                "Number": 462,
                "Name": "Night Sneaker",
                "JapaneseName": "ナイトウォーカー",
                "FrenchName": "Bottœil nocturne",
                "Identifier": "night-sneaker",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 4,
                "Wis": 4,
                "MaxHP": 1320,
                "MaxMP": 390,
                "MaxAtt": 490,
                "MaxDef": 350,
                "MaxAgi": 620,
                "MaxWis": 660,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 586,
                "FamilyId": 8,
                "RankId": 8,
                "Number": 514,
                "Name": "Nimzo",
                "JapaneseName": "ミルドラース",
                "FrenchName": "Nimzo",
                "Identifier": "nimzo",
                "HP": 4,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1330,
                "MaxMP": 350,
                "MaxAtt": 580,
                "MaxDef": 510,
                "MaxAgi": 460,
                "MaxWis": 640,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 366,
                "FamilyId": 2,
                "RankId": 5,
                "Number": 106,
                "Name": "Noble Gasbagon",
                "JapaneseName": "バルンバ",
                "FrenchName": "Gazosaure",
                "Identifier": "noble-gasbagon",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1390,
                "MaxMP": 290,
                "MaxAtt": 640,
                "MaxDef": 540,
                "MaxAgi": 440,
                "MaxWis": 350,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 636,
                "FamilyId": 8,
                "RankId": 9,
                "Number": 522,
                "Name": "Nokturnus",
                "JapaneseName": "ダークドレアム",
                "FrenchName": "Nokturnus",
                "Identifier": "nokturnus",
                "HP": 5,
                "MP": 2,
                "Att": 5,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1340,
                "MaxMP": 290,
                "MaxAtt": 740,
                "MaxDef": 370,
                "MaxAgi": 480,
                "MaxWis": 440,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 426,
                "FamilyId": 4,
                "RankId": 5,
                "Number": 255,
                "Name": "Notso Macho",
                "JapaneseName": "ダンビラムーチョ",
                "FrenchName": "Meno macho",
                "Identifier": "notso-macho",
                "HP": 3,
                "MP": 1,
                "Att": 4,
                "Def": 3,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1380,
                "MaxMP": 300,
                "MaxAtt": 670,
                "MaxDef": 530,
                "MaxAgi": 460,
                "MaxWis": 290,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 210,
                "FamilyId": 3,
                "RankId": 3,
                "Number": 161,
                "Name": "Octopot",
                "JapaneseName": "タコメット",
                "FrenchName": "Poulpe à calotte",
                "Identifier": "octopot",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 4,
                "Agi": 1,
                "Wis": 3,
                "MaxHP": 1370,
                "MaxMP": 440,
                "MaxAtt": 520,
                "MaxDef": 660,
                "MaxAgi": 320,
                "MaxWis": 640,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 211,
                "FamilyId": 3,
                "RankId": 2,
                "Number": 150,
                "Name": "Odd Cob",
                "JapaneseName": "キラーコーン",
                "FrenchName": "Déspirado",
                "Identifier": "odd-cob",
                "HP": 1,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1280,
                "MaxMP": 550,
                "MaxAtt": 610,
                "MaxDef": 380,
                "MaxAgi": 610,
                "MaxWis": 410,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 294,
                "FamilyId": 6,
                "RankId": 3,
                "Number": 374,
                "Name": "Ogre",
                "JapaneseName": "オーガー",
                "FrenchName": "Bouledogre",
                "Identifier": "ogre",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 360,
                "MaxAtt": 670,
                "MaxDef": 390,
                "MaxAgi": 460,
                "MaxWis": 410,
                "Trivia": "",
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 525,
                "FamilyId": 7,
                "RankId": 6,
                "Number": 484,
                "Name": "One-Man Army",
                "JapaneseName": "ソードイド",
                "FrenchName": "Squelétripe",
                "Identifier": "one-man-army",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 340,
                "MaxAtt": 630,
                "MaxDef": 430,
                "MaxAgi": 560,
                "MaxWis": 350,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 212,
                "FamilyId": 1,
                "RankId": 2,
                "Number": 17,
                "Name": "Onion Slime",
                "JapaneseName": "たまねぎスライム",
                "FrenchName": "Gluant bulbe",
                "Identifier": "onion-slime",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 1,
                "MaxHP": 1390,
                "MaxMP": 430,
                "MaxAtt": 510,
                "MaxDef": 530,
                "MaxAgi": 570,
                "MaxWis": 220,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 213,
                "FamilyId": 4,
                "RankId": 2,
                "Number": 218,
                "Name": "Orc",
                "JapaneseName": "オーク",
                "FrenchName": "Orque",
                "Identifier": "orc",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 360,
                "MaxAtt": 600,
                "MaxDef": 477,
                "MaxAgi": 493,
                "MaxWis": 520,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 424,
                "FamilyId": 4,
                "RankId": 5,
                "Number": 253,
                "Name": "Orc King",
                "JapaneseName": "オークキング",
                "FrenchName": "Roi orque",
                "Identifier": "orc-king",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1400,
                "MaxMP": 330,
                "MaxAtt": 580,
                "MaxDef": 410,
                "MaxAgi": 435,
                "MaxWis": 530,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 642,
                "FamilyId": 8,
                "RankId": 8,
                "Number": 501,
                "Name": "Orgodemir",
                "JapaneseName": "オルゴデミーラ",
                "FrenchName": "Orgodémir",
                "Identifier": "orgodemir",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 4,
                "Agi": 3,
                "Wis": 5,
                "MaxHP": 1240,
                "MaxMP": 470,
                "MaxAtt": 560,
                "MaxDef": 540,
                "MaxAgi": 490,
                "MaxWis": 830,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 214,
                "FamilyId": 3,
                "RankId": 1,
                "Number": 137,
                "Name": "Ornery Onion",
                "JapaneseName": "オニオーン",
                "FrenchName": "Vilpoireau",
                "Identifier": "ornery-onion",
                "HP": 1,
                "MP": 4,
                "Att": 1,
                "Def": 2,
                "Agi": 1,
                "Wis": 3,
                "MaxHP": 1390,
                "MaxMP": 620,
                "MaxAtt": 470,
                "MaxDef": 460,
                "MaxAgi": 330,
                "MaxWis": 660,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 559,
                "FamilyId": 2,
                "RankId": 6,
                "Number": 116,
                "Name": "Orochi",
                "JapaneseName": "やまたのおろち",
                "FrenchName": "Hydragon",
                "Identifier": "orochi",
                "HP": 4,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1420,
                "MaxMP": 310,
                "MaxAtt": 550,
                "MaxDef": 400,
                "MaxAgi": 390,
                "MaxWis": 630,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 467,
                "FamilyId": 5,
                "RankId": 7,
                "Number": 347,
                "Name": "Overkilling Machine",
                "JapaneseName": "キラーマシン2",
                "FrenchName": "Mékanotoké",
                "Identifier": "overkilling-machine",
                "HP": 3,
                "MP": 2,
                "Att": 4,
                "Def": 4,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1280,
                "MaxMP": 370,
                "MaxAtt": 670,
                "MaxDef": 560,
                "MaxAgi": 580,
                "MaxWis": 350,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 604,
                "FamilyId": 3,
                "RankId": 5,
                "Number": 185,
                "Name": "Overtoad",
                "JapaneseName": "だいおうガマ",
                "FrenchName": "Massacrapaud",
                "Identifier": "overtoad",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 360,
                "MaxAtt": 580,
                "MaxDef": 450,
                "MaxAgi": 510,
                "MaxWis": 470,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 392,
                "FamilyId": 3,
                "RankId": 4,
                "Number": 175,
                "Name": "Palooka Prawn",
                "JapaneseName": "ダンジョンえび",
                "FrenchName": "Gambastonneur",
                "Identifier": "palooka-prawn",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1400,
                "MaxMP": 420,
                "MaxAtt": 590,
                "MaxDef": 640,
                "MaxAgi": 390,
                "MaxWis": 280,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 215,
                "FamilyId": 4,
                "RankId": 1,
                "Number": 210,
                "Name": "Pan Piper",
                "JapaneseName": "コサックシープ",
                "FrenchName": "Bélicorne",
                "Identifier": "pan-piper",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1360,
                "MaxMP": 320,
                "MaxAtt": 550,
                "MaxDef": 550,
                "MaxAgi": 460,
                "MaxWis": 570,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 615,
                "FamilyId": 5,
                "RankId": 7,
                "Number": 350,
                "Name": "Pandora's Box",
                "JapaneseName": "パンドラボックス",
                "FrenchName": "Boîte de pandore",
                "Identifier": "pandoras-box",
                "HP": 4,
                "MP": 2,
                "Att": 2,
                "Def": 4,
                "Agi": 4,
                "Wis": 1,
                "MaxHP": 1420,
                "MaxMP": 340,
                "MaxAtt": 430,
                "MaxDef": 610,
                "MaxAgi": 560,
                "MaxWis": 290,
                "Trivia": null,
                "EggTypeId": 4,
                "Notes": null
              },
              {
                "MonsterId": 445,
                "FamilyId": 5,
                "RankId": 4,
                "Number": 316,
                "Name": "Paralyslicer",
                "JapaneseName": "しびれだんびら",
                "FrenchName": "Paralysabre",
                "Identifier": "paralyslicer",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1350,
                "MaxMP": 320,
                "MaxAtt": 590,
                "MaxDef": 520,
                "MaxAgi": 470,
                "MaxWis": 540,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 318,
                "FamilyId": 3,
                "RankId": 3,
                "Number": 162,
                "Name": "Parched Peckerel",
                "JapaneseName": "デザートランナー",
                "FrenchName": "Accélhéron",
                "Identifier": "parched-peckerel",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 340,
                "MaxAtt": 500,
                "MaxDef": 530,
                "MaxAgi": 550,
                "MaxWis": 450,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 333,
                "FamilyId": 1,
                "RankId": 5,
                "Number": 41,
                "Name": "Pasty Pastry",
                "JapaneseName": "コロネホワイト",
                "FrenchName": "Gluenroulé",
                "Identifier": "pasty-pastry",
                "HP": 3,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1390,
                "MaxMP": 450,
                "MaxAtt": 510,
                "MaxDef": 400,
                "MaxAgi": 420,
                "MaxWis": 630,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 501,
                "FamilyId": 6,
                "RankId": 7,
                "Number": 422,
                "Name": "Pazuzu",
                "JapaneseName": "バズズ",
                "FrenchName": "Pazuzu",
                "Identifier": "pazuzu",
                "HP": 3,
                "MP": 2,
                "Att": 2,
                "Def": 4,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1340,
                "MaxMP": 350,
                "MaxAtt": 510,
                "MaxDef": 560,
                "MaxAgi": 490,
                "MaxWis": 630,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 287,
                "FamilyId": 6,
                "RankId": 3,
                "Number": 379,
                "Name": "Peeper",
                "JapaneseName": "スペクテット",
                "FrenchName": "Matœil",
                "Identifier": "peeper",
                "HP": 0,
                "MP": 0,
                "Att": 0,
                "Def": 0,
                "Agi": 0,
                "Wis": 0,
                "MaxHP": 1390,
                "MaxMP": 360,
                "MaxAtt": 660,
                "MaxDef": 470,
                "MaxAgi": 400,
                "MaxWis": 390,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 315,
                "FamilyId": 7,
                "RankId": 3,
                "Number": 455,
                "Name": "Phantom Fencer",
                "JapaneseName": "ぼうれい剣士",
                "FrenchName": "Escrimeur fantôme",
                "Identifier": "phantom-fencer",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 1,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 370,
                "MaxAtt": 600,
                "MaxDef": 350,
                "MaxAgi": 560,
                "MaxWis": 460,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 519,
                "FamilyId": 7,
                "RankId": 5,
                "Number": 474,
                "Name": "Phantom Swordsman",
                "JapaneseName": "ソードファントム",
                "FrenchName": "Épéiste fantôme",
                "Identifier": "phantom-swordsman",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1300,
                "MaxMP": 440,
                "MaxAtt": 600,
                "MaxDef": 480,
                "MaxAgi": 560,
                "MaxWis": 460,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 410,
                "FamilyId": 3,
                "RankId": 7,
                "Number": 200,
                "Name": "Phoenix",
                "JapaneseName": "ほうおう",
                "FrenchName": "Phénix",
                "Identifier": "phoenix",
                "HP": 3,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 5,
                "Wis": 3,
                "MaxHP": 1320,
                "MaxMP": 450,
                "MaxAtt": 470,
                "MaxDef": 370,
                "MaxAgi": 630,
                "MaxWis": 600,
                "Trivia": null,
                "EggTypeId": 4,
                "Notes": null
              },
              {
                "MonsterId": 216,
                "FamilyId": 6,
                "RankId": 2,
                "Number": 363,
                "Name": "Pickayune",
                "JapaneseName": "おにこぞう",
                "FrenchName": "Démonius",
                "Identifier": "pickayune",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1330,
                "MaxMP": 410,
                "MaxAtt": 590,
                "MaxDef": 520,
                "MaxAgi": 490,
                "MaxWis": 490,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 217,
                "FamilyId": 6,
                "RankId": 1,
                "Number": 357,
                "Name": "Picksy",
                "JapaneseName": "ピクシー",
                "FrenchName": "Chérubus",
                "Identifier": "picksy",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1380,
                "MaxMP": 330,
                "MaxAtt": 590,
                "MaxDef": 430,
                "MaxAgi": 530,
                "MaxWis": 380,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 218,
                "FamilyId": 4,
                "RankId": 1,
                "Number": 216,
                "Name": "Platypunk",
                "JapaneseName": "ももんじゃ",
                "FrenchName": "Ornithox",
                "Identifier": "platypunk",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1340,
                "MaxMP": 380,
                "MaxAtt": 610,
                "MaxDef": 600,
                "MaxAgi": 490,
                "MaxWis": 360,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 219,
                "FamilyId": 5,
                "RankId": 2,
                "Number": 299,
                "Name": "Pocus Poppet",
                "JapaneseName": "ミステリドール",
                "FrenchName": "Talismaboule",
                "Identifier": "pocus-poppet",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1320,
                "MaxMP": 500,
                "MaxAtt": 500,
                "MaxDef": 530,
                "MaxAgi": 490,
                "MaxWis": 610,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 220,
                "FamilyId": 3,
                "RankId": 2,
                "Number": 152,
                "Name": "Pogoin' Penguin",
                "JapaneseName": "タップペンギー",
                "FrenchName": "Galopingouin",
                "Identifier": "pogoin-penguin",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1330,
                "MaxMP": 300,
                "MaxAtt": 550,
                "MaxDef": 550,
                "MaxAgi": 580,
                "MaxWis": 470,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 221,
                "FamilyId": 4,
                "RankId": 2,
                "Number": 217,
                "Name": "Powie Yowie",
                "JapaneseName": "イエティ",
                "FrenchName": "Yéti yétu",
                "Identifier": "powie-yowie",
                "HP": 1,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 300,
                "MaxAtt": 630,
                "MaxDef": 529,
                "MaxAgi": 511,
                "MaxWis": 430,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 298,
                "FamilyId": 5,
                "RankId": 3,
                "Number": 302,
                "Name": "Prancing Pillar",
                "JapaneseName": "エンタシスマン",
                "FrenchName": "Pilier de bal",
                "Identifier": "prancing-pillar",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1380,
                "MaxMP": 360,
                "MaxAtt": 540,
                "MaxDef": 560,
                "MaxAgi": 450,
                "MaxWis": 480,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 413,
                "FamilyId": 3,
                "RankId": 8,
                "Number": 203,
                "Name": "Prism peacock",
                "JapaneseName": "にじくじゃく",
                "FrenchName": "Dark-en-ciel",
                "Identifier": "prism-peacock",
                "HP": 4,
                "MP": 4,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 500,
                "MaxAtt": 590,
                "MaxDef": 410,
                "MaxAgi": 490,
                "MaxWis": 350,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 565,
                "FamilyId": 6,
                "RankId": 7,
                "Number": 416,
                "Name": "Pruslas",
                "JapaneseName": "ギガデーモン",
                "FrenchName": "Pruslas",
                "Identifier": "pruslas",
                "HP": 4,
                "MP": 2,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1420,
                "MaxMP": 310,
                "MaxAtt": 590,
                "MaxDef": 590,
                "MaxAgi": 370,
                "MaxWis": 400,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 633,
                "FamilyId": 8,
                "RankId": 8,
                "Number": 509,
                "Name": "Psaro the Manslayer",
                "JapaneseName": "デスピサロ",
                "FrenchName": "Psaro l'Exterminateur",
                "Identifier": "psaro-the-manslayer",
                "HP": 4,
                "MP": 2,
                "Att": 4,
                "Def": 4,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1320,
                "MaxMP": 300,
                "MaxAtt": 640,
                "MaxDef": 590,
                "MaxAgi": 510,
                "MaxWis": 430,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 473,
                "FamilyId": 6,
                "RankId": 4,
                "Number": 387,
                "Name": "Psaro's Pawn",
                "JapaneseName": "ピサロのてさき",
                "FrenchName": "Sbire de Psaro",
                "Identifier": "psaros-pawn",
                "HP": 2,
                "MP": 4,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1310,
                "MaxMP": 550,
                "MaxAtt": 520,
                "MaxDef": 550,
                "MaxAgi": 460,
                "MaxWis": 600,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 222,
                "FamilyId": 2,
                "RankId": 1,
                "Number": 71,
                "Name": "Pteranodon",
                "JapaneseName": "プテラノドン",
                "FrenchName": "Ptéranodon",
                "Identifier": "pteranodon",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 1,
                "Agi": 3,
                "Wis": 1,
                "MaxHP": 1360,
                "MaxMP": 340,
                "MaxAtt": 580,
                "MaxDef": 350,
                "MaxAgi": 610,
                "MaxWis": 390,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 305,
                "FamilyId": 3,
                "RankId": 3,
                "Number": 157,
                "Name": "Puffpoise",
                "JapaneseName": "イルカちょうちん",
                "FrenchName": "Globi",
                "Identifier": "puffpoise",
                "HP": 2,
                "MP": 1,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1410,
                "MaxMP": 280,
                "MaxAtt": 480,
                "MaxDef": 600,
                "MaxAgi": 460,
                "MaxWis": 500,
                "Trivia": "",
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 436,
                "FamilyId": 4,
                "RankId": 7,
                "Number": 271,
                "Name": "Purrgatroyd",
                "JapaneseName": "キャットリベリオ",
                "FrenchName": "Charambol",
                "Identifier": "purrgatroyd",
                "HP": 2,
                "MP": 3,
                "Att": 4,
                "Def": 2,
                "Agi": 5,
                "Wis": 3,
                "MaxHP": 1240,
                "MaxMP": 420,
                "MaxAtt": 650,
                "MaxDef": 430,
                "MaxAgi": 660,
                "MaxWis": 470,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 223,
                "FamilyId": 7,
                "RankId": 1,
                "Number": 428,
                "Name": "Putrefido",
                "JapaneseName": "アニマルゾンビ",
                "FrenchName": "Zombeagle",
                "Identifier": "putrefido",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1380,
                "MaxMP": 500,
                "MaxAtt": 620,
                "MaxDef": 400,
                "MaxAgi": 470,
                "MaxWis": 300,
                "Trivia": "These cadaverous canines originally died of exhaustion before being brought back to life by the powers of darkness, though any smarts they had are long gone.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 341,
                "FamilyId": 1,
                "RankId": 6,
                "Number": 51,
                "Name": "Queen Slime",
                "JapaneseName": "クイーンスライム",
                "FrenchName": "Reine gluante",
                "Identifier": "queen-slime",
                "HP": 3,
                "MP": 5,
                "Att": 1,
                "Def": 2,
                "Agi": 2,
                "Wis": 5,
                "MaxHP": 1360,
                "MaxMP": 650,
                "MaxAtt": 390,
                "MaxDef": 350,
                "MaxAgi": 440,
                "MaxWis": 800,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 500,
                "FamilyId": 6,
                "RankId": 7,
                "Number": 421,
                "Name": "Rabid Rector",
                "JapaneseName": "スカイシーカー",
                "FrenchName": "Vicaire délétère",
                "Identifier": "rabid-rector",
                "HP": 3,
                "MP": 5,
                "Att": 1,
                "Def": 1,
                "Agi": 3,
                "Wis": 5,
                "MaxHP": 1340,
                "MaxMP": 700,
                "MaxAtt": 360,
                "MaxDef": 310,
                "MaxAgi": 520,
                "MaxWis": 770,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 629,
                "FamilyId": 8,
                "RankId": 9,
                "Number": 523,
                "Name": "Ramia",
                "JapaneseName": "ラーミア",
                "FrenchName": "Ramia",
                "Identifier": "ramia",
                "HP": 5,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 5,
                "Wis": 4,
                "MaxHP": 1360,
                "MaxMP": 320,
                "MaxAtt": 520,
                "MaxDef": 560,
                "MaxAgi": 450,
                "MaxWis": 640,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 224,
                "FamilyId": 2,
                "RankId": 2,
                "Number": 78,
                "Name": "Raptile",
                "JapaneseName": "スマイルリザード",
                "FrenchName": "Zenzard",
                "Identifier": "raptile",
                "HP": 2,
                "MP": 1,
                "Att": 1,
                "Def": 1,
                "Agi": 3,
                "Wis": 1,
                "MaxHP": 1430,
                "MaxMP": 330,
                "MaxAtt": 460,
                "MaxDef": 350,
                "MaxAgi": 620,
                "MaxWis": 340,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 561,
                "FamilyId": 2,
                "RankId": 7,
                "Number": 118,
                "Name": "Rashaverak",
                "JapaneseName": "アンドレアル",
                "FrenchName": "Rashaverak",
                "Identifier": "rashaverak",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1330,
                "MaxMP": 350,
                "MaxAtt": 590,
                "MaxDef": 510,
                "MaxAgi": 510,
                "MaxWis": 520,
                "Trivia": null,
                "EggTypeId": 4,
                "Notes": null
              },
              {
                "MonsterId": 225,
                "FamilyId": 4,
                "RankId": 3,
                "Number": 228,
                "Name": "Ratatattack",
                "JapaneseName": "エビルハムスター",
                "FrenchName": "Ratattaque",
                "Identifier": "ratatattack",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 350,
                "MaxAtt": 600,
                "MaxDef": 450,
                "MaxAgi": 560,
                "MaxWis": 420,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 538,
                "FamilyId": 8,
                "RankId": 8,
                "Number": 505,
                "Name": "Razerburn",
                "JapaneseName": "守護者ラズバーン",
                "FrenchName": "Razban",
                "Identifier": "razerburn",
                "HP": 3,
                "MP": 2,
                "Att": 5,
                "Def": 4,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1260,
                "MaxMP": 290,
                "MaxAtt": 690,
                "MaxDef": 570,
                "MaxAgi": 510,
                "MaxWis": 600,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 226,
                "FamilyId": 7,
                "RankId": 2,
                "Number": 440,
                "Name": "Restless Armour",
                "JapaneseName": "さまようよろい",
                "FrenchName": "Armure errante",
                "Identifier": "restless-armour",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 4,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1330,
                "MaxMP": 360,
                "MaxAtt": 580,
                "MaxDef": 690,
                "MaxAgi": 470,
                "MaxWis": 430,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 618,
                "FamilyId": 8,
                "RankId": 8,
                "Number": 500,
                "Name": "Rhapthorne",
                "JapaneseName": "暗黒神ラプソーン",
                "FrenchName": "Rhaphtorne",
                "Identifier": "rhapthorne",
                "HP": 5,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 5,
                "MaxHP": 1410,
                "MaxMP": 370,
                "MaxAtt": 420,
                "MaxDef": 520,
                "MaxAgi": 370,
                "MaxWis": 790,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 560,
                "FamilyId": 4,
                "RankId": 4,
                "Number": 250,
                "Name": "Rhinoceraxe",
                "JapaneseName": "ライノソルジャー",
                "FrenchName": "Rhinocérache",
                "Identifier": "rhinoceraxe",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 4,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1320,
                "MaxMP": 450,
                "MaxAtt": 590,
                "MaxDef": 630,
                "MaxAgi": 500,
                "MaxWis": 360,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 416,
                "FamilyId": 4,
                "RankId": 4,
                "Number": 239,
                "Name": "Ripped Rabbit",
                "JapaneseName": "あらくれチャッピー",
                "FrenchName": "Pikostaud",
                "Identifier": "ripped-rabbit",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 1,
                "MaxHP": 1390,
                "MaxMP": 290,
                "MaxAtt": 640,
                "MaxDef": 380,
                "MaxAgi": 550,
                "MaxWis": 290,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 227,
                "FamilyId": 4,
                "RankId": 2,
                "Number": 222,
                "Name": "Robber Rabbit",
                "JapaneseName": "ぬすっとウサギ",
                "FrenchName": "Pikassiette",
                "Identifier": "robber-rabbit",
                "HP": 1,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1330,
                "MaxMP": 350,
                "MaxAtt": 610,
                "MaxDef": 430,
                "MaxAgi": 570,
                "MaxWis": 440,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 533,
                "FamilyId": 8,
                "RankId": 5,
                "Number": 497,
                "Name": "Robin 'ood",
                "JapaneseName": "カンダタ",
                "FrenchName": "Chaperon vert",
                "Identifier": "robin-ood",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1320,
                "MaxMP": 460,
                "MaxAtt": 610,
                "MaxDef": 510,
                "MaxAgi": 520,
                "MaxWis": 390,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 309,
                "FamilyId": 5,
                "RankId": 3,
                "Number": 310,
                "Name": "Rockbomb",
                "JapaneseName": "ばくだんいわ",
                "FrenchName": "Rochexplosif",
                "Identifier": "rockbomb",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 5,
                "Agi": 1,
                "Wis": 3,
                "MaxHP": 1350,
                "MaxMP": 280,
                "MaxAtt": 620,
                "MaxDef": 780,
                "MaxAgi": 320,
                "MaxWis": 560,
                "Trivia": "",
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 385,
                "FamilyId": 3,
                "RankId": 4,
                "Number": 168,
                "Name": "Rockin' Rockhopper",
                "JapaneseName": "岩とびあくま",
                "FrenchName": "Bandit manchot",
                "Identifier": "rockin-rockhopper",
                "HP": 1,
                "MP": 3,
                "Att": 3,
                "Def": 3,
                "Agi": 5,
                "Wis": 3,
                "MaxHP": 1190,
                "MaxMP": 450,
                "MaxAtt": 560,
                "MaxDef": 510,
                "MaxAgi": 730,
                "MaxWis": 600,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 402,
                "FamilyId": 3,
                "RankId": 5,
                "Number": 188,
                "Name": "Roistering Rooster",
                "JapaneseName": "レッドシャモ",
                "FrenchName": "Ergo-go-go",
                "Identifier": "roistering-rooster",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 3,
                "Agi": 4,
                "Wis": 4,
                "MaxHP": 1260,
                "MaxMP": 350,
                "MaxAtt": 540,
                "MaxDef": 500,
                "MaxAgi": 640,
                "MaxWis": 650,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 438,
                "FamilyId": 4,
                "RankId": 7,
                "Number": 274,
                "Name": "Ronin Raccoon",
                "JapaneseName": "心眼たぬき",
                "FrenchName": "Raton bâton",
                "Identifier": "ronin-raccoon",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 5,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 440,
                "MaxAtt": 560,
                "MaxDef": 350,
                "MaxAgi": 620,
                "MaxWis": 390,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 558,
                "FamilyId": 6,
                "RankId": 5,
                "Number": 402,
                "Name": "Roseguardin",
                "JapaneseName": "ピサロナイト",
                "FrenchName": "Sire Rosegarde",
                "Identifier": "roseguardin",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 360,
                "MaxAtt": 580,
                "MaxDef": 650,
                "MaxAgi": 420,
                "MaxWis": 490,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 291,
                "FamilyId": 4,
                "RankId": 3,
                "Number": 238,
                "Name": "Rotten Cotton",
                "JapaneseName": "モコモコじゅう",
                "FrenchName": "Putrikoton",
                "Identifier": "rotten-cotton",
                "HP": 0,
                "MP": 0,
                "Att": 0,
                "Def": 0,
                "Agi": 0,
                "Wis": 0,
                "MaxHP": 1350,
                "MaxMP": 380,
                "MaxAtt": 510,
                "MaxDef": 540,
                "MaxAgi": 545,
                "MaxWis": 470,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 375,
                "FamilyId": 2,
                "RankId": 7,
                "Number": 119,
                "Name": "Royal Reptile",
                "JapaneseName": "カイザードラゴン",
                "FrenchName": "Reptile royal",
                "Identifier": "royal-reptile",
                "HP": 4,
                "MP": 1,
                "Att": 2,
                "Def": 4,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1400,
                "MaxMP": 300,
                "MaxAtt": 520,
                "MaxDef": 590,
                "MaxAgi": 390,
                "MaxWis": 590,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 228,
                "FamilyId": 1,
                "RankId": 3,
                "Number": 24,
                "Name": "Rubble Slime",
                "JapaneseName": "ストーンスライム",
                "FrenchName": "Slurpierre",
                "Identifier": "rubble-slime",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 4,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 380,
                "MaxAtt": 540,
                "MaxDef": 690,
                "MaxAgi": 400,
                "MaxWis": 510,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 448,
                "FamilyId": 5,
                "RankId": 4,
                "Number": 319,
                "Name": "Saccharine Sacksquatch",
                "JapaneseName": "ハニーイーター",
                "FrenchName": "Sacamiel",
                "Identifier": "saccharine-sacksquatch",
                "HP": 3,
                "MP": 4,
                "Att": 1,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1410,
                "MaxMP": 540,
                "MaxAtt": 420,
                "MaxDef": 530,
                "MaxAgi": 410,
                "MaxWis": 530,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 229,
                "FamilyId": 5,
                "RankId": 1,
                "Number": 284,
                "Name": "Sacksquatch",
                "JapaneseName": "ドロザラー",
                "FrenchName": "Sacasable",
                "Identifier": "sacksquatch",
                "HP": 1,
                "MP": 3,
                "Att": 1,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1390,
                "MaxMP": 540,
                "MaxAtt": 440,
                "MaxDef": 540,
                "MaxAgi": 430,
                "MaxWis": 520,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 575,
                "FamilyId": 2,
                "RankId": 4,
                "Number": 95,
                "Name": "Saltwater Stallion",
                "JapaneseName": "ドラゴンポップ",
                "FrenchName": "Destrier de l'estran",
                "Identifier": "saltwater-stallion",
                "HP": 2,
                "MP": 4,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 600,
                "MaxAtt": 490,
                "MaxDef": 400,
                "MaxAgi": 550,
                "MaxWis": 420,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 230,
                "FamilyId": 1,
                "RankId": 1,
                "Number": 5,
                "Name": "Scallop Slime",
                "JapaneseName": "パールスライム",
                "FrenchName": "Gluître",
                "Identifier": "scallop-slime",
                "HP": 1,
                "MP": 2,
                "Att": 1,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 410,
                "MaxAtt": 460,
                "MaxDef": 600,
                "MaxAgi": 490,
                "MaxWis": 550,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 231,
                "FamilyId": 7,
                "RankId": 2,
                "Number": 438,
                "Name": "Scarfish",
                "JapaneseName": "おばけヒトデ",
                "FrenchName": "Mauvaise étoile",
                "Identifier": "scarfish",
                "HP": 2,
                "MP": 1,
                "Att": 1,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1410,
                "MaxMP": 320,
                "MaxAtt": 410,
                "MaxDef": 520,
                "MaxAgi": 510,
                "MaxWis": 580,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 232,
                "FamilyId": 3,
                "RankId": 2,
                "Number": 154,
                "Name": "Scissor Beatle",
                "JapaneseName": "はさみくわがた",
                "FrenchName": "Scarapince",
                "Identifier": "scissor-beatle",
                "HP": 2,
                "MP": 1,
                "Att": 2,
                "Def": 4,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1390,
                "MaxMP": 350,
                "MaxAtt": 580,
                "MaxDef": 720,
                "MaxAgi": 410,
                "MaxWis": 290,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 233,
                "FamilyId": 3,
                "RankId": 3,
                "Number": 159,
                "Name": "Scornet",
                "JapaneseName": "キラービー",
                "FrenchName": "Dardtagnan",
                "Identifier": "scornet",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 1,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 350,
                "MaxAtt": 510,
                "MaxDef": 350,
                "MaxAgi": 680,
                "MaxWis": 380,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 401,
                "FamilyId": 3,
                "RankId": 5,
                "Number": 187,
                "Name": "Scourgette",
                "JapaneseName": "ブラックベジター",
                "FrenchName": "Secourgette",
                "Identifier": "scourgette",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1340,
                "MaxMP": 480,
                "MaxAtt": 500,
                "MaxDef": 400,
                "MaxAgi": 470,
                "MaxWis": 720,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 547,
                "FamilyId": 8,
                "RankId": 8,
                "Number": 518,
                "Name": "Scruffy",
                "JapaneseName": "ワルぼう",
                "FrenchName": "Poupouille",
                "Identifier": "scruffy",
                "HP": 4,
                "MP": 4,
                "Att": 2,
                "Def": 2,
                "Agi": 4,
                "Wis": 4,
                "MaxHP": 1310,
                "MaxMP": 590,
                "MaxAtt": 490,
                "MaxDef": 330,
                "MaxAgi": 560,
                "MaxWis": 640,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 475,
                "FamilyId": 6,
                "RankId": 4,
                "Number": 389,
                "Name": "Sculptrice",
                "JapaneseName": "ヘルビースト",
                "FrenchName": "Glargouille",
                "Identifier": "sculptrice",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 350,
                "MaxAtt": 600,
                "MaxDef": 640,
                "MaxAgi": 410,
                "MaxWis": 450,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 327,
                "FamilyId": 1,
                "RankId": 4,
                "Number": 34,
                "Name": "Scuttle Slime",
                "JapaneseName": "石炭つむり",
                "FrenchName": "Gluantharcite",
                "Identifier": "scuttle-slime",
                "HP": 3,
                "MP": 2,
                "Att": 2,
                "Def": 4,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1390,
                "MaxMP": 360,
                "MaxAtt": 540,
                "MaxDef": 640,
                "MaxAgi": 440,
                "MaxWis": 380,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 271,
                "FamilyId": 6,
                "RankId": 2,
                "Number": 368,
                "Name": "See Urchin",
                "JapaneseName": "シーメーダ",
                "FrenchName": "Biglœil",
                "Identifier": "see-urchin",
                "HP": 1,
                "MP": 3,
                "Att": 1,
                "Def": 1,
                "Agi": 4,
                "Wis": 3,
                "MaxHP": 1310,
                "MaxMP": 580,
                "MaxAtt": 360,
                "MaxDef": 360,
                "MaxAgi": 690,
                "MaxWis": 620,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 518,
                "FamilyId": 7,
                "RankId": 5,
                "Number": 472,
                "Name": "Sekerleton",
                "JapaneseName": "しにがみ",
                "FrenchName": "Berserkerlette",
                "Identifier": "sekerleton",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 1,
                "Agi": 4,
                "Wis": 1,
                "MaxHP": 1390,
                "MaxMP": 320,
                "MaxAtt": 620,
                "MaxDef": 320,
                "MaxAgi": 580,
                "MaxWis": 300,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 616,
                "FamilyId": 2,
                "RankId": 7,
                "Number": 125,
                "Name": "Serpent of the Scales",
                "JapaneseName": "ひかりの番人",
                "FrenchName": "Serpent des sentences",
                "Identifier": "serpent-of-the-scales",
                "HP": 4,
                "MP": 2,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1430,
                "MaxMP": 320,
                "MaxAtt": 590,
                "MaxDef": 610,
                "MaxAgi": 370,
                "MaxWis": 330,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 234,
                "FamilyId": 7,
                "RankId": 2,
                "Number": 441,
                "Name": "Shadow",
                "JapaneseName": "シャドー",
                "FrenchName": "Ombre",
                "Identifier": "shadow",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 4,
                "Wis": 3,
                "MaxHP": 1270,
                "MaxMP": 440,
                "MaxAtt": 480,
                "MaxDef": 470,
                "MaxAgi": 670,
                "MaxWis": 610,
                "Trivia": "These monsters are said to have been born in the depths of an unfathomably deep darkness. Adept at imitation, they can even forget their natural appearance if they spend long enough shadowing someone else.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 335,
                "FamilyId": 1,
                "RankId": 5,
                "Number": 43,
                "Name": "Shadow Slime",
                "JapaneseName": "スライムダーク",
                "FrenchName": "Gluant de l'ombre",
                "Identifier": "shadow-slime",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1290,
                "MaxMP": 470,
                "MaxAtt": 560,
                "MaxDef": 450,
                "MaxAgi": 600,
                "MaxWis": 500,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 235,
                "FamilyId": 4,
                "RankId": 1,
                "Number": 212,
                "Name": "Sham Hatwitch",
                "JapaneseName": "ビッグハット",
                "FrenchName": "Chaporc magique",
                "Identifier": "sham-hatwitch",
                "HP": 1,
                "MP": 1,
                "Att": 1,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 360,
                "MaxAtt": 470,
                "MaxDef": 630,
                "MaxAgi": 485,
                "MaxWis": 560,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 236,
                "FamilyId": 1,
                "RankId": 1,
                "Number": 3,
                "Name": "Shell Slime",
                "JapaneseName": "スライムつむり",
                "FrenchName": "Gluanbulot",
                "Identifier": "shell-slime",
                "HP": 2,
                "MP": 3,
                "Att": 1,
                "Def": 5,
                "Agi": 1,
                "Wis": 2,
                "MaxHP": 1430,
                "MaxMP": 520,
                "MaxAtt": 380,
                "MaxDef": 840,
                "MaxAgi": 280,
                "MaxWis": 500,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 105,
                "FamilyId": 1,
                "RankId": 2,
                "Number": 16,
                "Name": "She-Slime",
                "JapaneseName": "スライムベス",
                "FrenchName": "Gluante",
                "Identifier": "she-slime",
                "HP": 3,
                "MP": 2,
                "Att": 2,
                "Def": 1,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1480,
                "MaxMP": 400,
                "MaxAtt": 530,
                "MaxDef": 350,
                "MaxAgi": 450,
                "MaxWis": 270,
                "Trivia": "These slimes are proud of their quirky colouration, which is likely the product of a genetic fluke. They feel faintly warm to the touch.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 447,
                "FamilyId": 5,
                "RankId": 4,
                "Number": 318,
                "Name": "Shivery Shrubbery",
                "JapaneseName": "デビルスノー",
                "FrenchName": "Cryfolia",
                "Identifier": "shivery-shrubbery",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 4,
                "Wis": 3,
                "MaxHP": 1290,
                "MaxMP": 450,
                "MaxAtt": 530,
                "MaxDef": 410,
                "MaxAgi": 590,
                "MaxWis": 640,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 343,
                "FamilyId": 1,
                "RankId": 6,
                "Number": 53,
                "Name": "Shogum",
                "JapaneseName": "スライムジェネラル",
                "FrenchName": "Monte-gluancien",
                "Identifier": "shogum",
                "HP": 2,
                "MP": 4,
                "Att": 4,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1260,
                "MaxMP": 580,
                "MaxAtt": 660,
                "MaxDef": 450,
                "MaxAgi": 460,
                "MaxWis": 590,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 472,
                "FamilyId": 6,
                "RankId": 4,
                "Number": 386,
                "Name": "Silvapithecus",
                "JapaneseName": "シルバーデビル",
                "FrenchName": "Silvapithèque",
                "Identifier": "silvapithecus",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1340,
                "MaxMP": 450,
                "MaxAtt": 440,
                "MaxDef": 560,
                "MaxAgi": 500,
                "MaxWis": 650,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 377,
                "FamilyId": 2,
                "RankId": 7,
                "Number": 123,
                "Name": "Silver Serpent",
                "JapaneseName": "シルバーナーガ",
                "FrenchName": "Apode argenté",
                "Identifier": "silver-serpent",
                "HP": 3,
                "MP": 2,
                "Att": 4,
                "Def": 1,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 330,
                "MaxAtt": 650,
                "MaxDef": 310,
                "MaxAgi": 580,
                "MaxWis": 440,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 481,
                "FamilyId": 6,
                "RankId": 5,
                "Number": 396,
                "Name": "Sintaur",
                "JapaneseName": "ずしおうまる",
                "FrenchName": "Troublosaure",
                "Identifier": "sintaur",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 350,
                "MaxAtt": 620,
                "MaxDef": 450,
                "MaxAgi": 460,
                "MaxWis": 460,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 415,
                "FamilyId": 7,
                "RankId": 6,
                "Number": 482,
                "Name": "Skelegon",
                "JapaneseName": "スカルゴン",
                "FrenchName": "Dragos",
                "Identifier": "skelegon",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1410,
                "MaxMP": 280,
                "MaxAtt": 640,
                "MaxDef": 480,
                "MaxAgi": 440,
                "MaxWis": 340,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 238,
                "FamilyId": 7,
                "RankId": 1,
                "Number": 431,
                "Name": "Skeleton",
                "JapaneseName": "がいこつ",
                "FrenchName": "Squelette",
                "Identifier": "skeleton",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1410,
                "MaxMP": 280,
                "MaxAtt": 610,
                "MaxDef": 510,
                "MaxAgi": 420,
                "MaxWis": 410,
                "Trivia": "Recycled from the bodies of fallen warriors, these unfortunate cadavers truly get worked to the bone.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 296,
                "FamilyId": 7,
                "RankId": 3,
                "Number": 450,
                "Name": "Skeleton Soldier",
                "JapaneseName": "しりょうのきし",
                "FrenchName": "Soldat squelette",
                "Identifier": "skeleton-soldier",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1390,
                "MaxMP": 400,
                "MaxAtt": 580,
                "MaxDef": 460,
                "MaxAgi": 480,
                "MaxWis": 360,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 508,
                "FamilyId": 7,
                "RankId": 4,
                "Number": 460,
                "Name": "Skeleton Swordsman",
                "JapaneseName": "がいこつけんし",
                "FrenchName": "Squelépéiste",
                "Identifier": "skeleton-swordsman",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 1,
                "Agi": 3,
                "Wis": 1,
                "MaxHP": 1410,
                "MaxMP": 310,
                "MaxAtt": 660,
                "MaxDef": 310,
                "MaxAgi": 500,
                "MaxWis": 320,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 520,
                "FamilyId": 7,
                "RankId": 5,
                "Number": 476,
                "Name": "Skellyfish",
                "JapaneseName": "どくろクラゲ",
                "FrenchName": "Squelméduse",
                "Identifier": "skellyfish",
                "HP": 2,
                "MP": 4,
                "Att": 2,
                "Def": 1,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1360,
                "MaxMP": 620,
                "MaxAtt": 550,
                "MaxDef": 270,
                "MaxAgi": 430,
                "MaxWis": 610,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 273,
                "FamilyId": 7,
                "RankId": 1,
                "Number": 434,
                "Name": "Skipper",
                "JapaneseName": "スキッパー",
                "FrenchName": "Bottœil",
                "Identifier": "skipper",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1320,
                "MaxMP": 380,
                "MaxAtt": 560,
                "MaxDef": 630,
                "MaxAgi": 530,
                "MaxWis": 430,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 239,
                "FamilyId": 7,
                "RankId": 2,
                "Number": 442,
                "Name": "Skullrider",
                "JapaneseName": "スカルライダー",
                "FrenchName": "Cavale-crâne",
                "Identifier": "skullrider",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 1,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1390,
                "MaxMP": 430,
                "MaxAtt": 520,
                "MaxDef": 330,
                "MaxAgi": 470,
                "MaxWis": 600,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 240,
                "FamilyId": 1,
                "RankId": 3,
                "Number": 26,
                "Name": "Slick Slime",
                "JapaneseName": "スライムタール",
                "FrenchName": "Gluant de poix",
                "Identifier": "slick-slime",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 410,
                "MaxAtt": 490,
                "MaxDef": 380,
                "MaxAgi": 630,
                "MaxWis": 510,
                "Trivia": "",
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 101,
                "FamilyId": 1,
                "RankId": 1,
                "Number": 1,
                "Name": "Slime",
                "JapaneseName": "スライム",
                "FrenchName": "Gluant",
                "Identifier": "slime",
                "HP": 1,
                "MP": 2,
                "Att": 1,
                "Def": 1,
                "Agi": 3,
                "Wis": 1,
                "MaxHP": 1410,
                "MaxMP": 430,
                "MaxAtt": 460,
                "MaxDef": 370,
                "MaxAgi": 640,
                "MaxWis": 260,
                "Trivia": "Adored by all for its flexy physique and funny face, this little monster is something of an icon. Who wouldn't want one for a pal?",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 17,
                "FamilyId": 1,
                "RankId": 7,
                "Number": null,
                "Name": "Slime Family (A)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "slime-a",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 10,
                "FamilyId": 1,
                "RankId": 10,
                "Number": null,
                "Name": "Slime Family (Any)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "slime-any",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 16,
                "FamilyId": 1,
                "RankId": 6,
                "Number": null,
                "Name": "Slime Family (B)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "slime-b",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 15,
                "FamilyId": 1,
                "RankId": 5,
                "Number": null,
                "Name": "Slime Family (C)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "slime-c",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 14,
                "FamilyId": 1,
                "RankId": 4,
                "Number": null,
                "Name": "Slime Family (D)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "slime-d",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 13,
                "FamilyId": 1,
                "RankId": 3,
                "Number": null,
                "Name": "Slime Family (E)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "slime-e",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 12,
                "FamilyId": 1,
                "RankId": 2,
                "Number": null,
                "Name": "Slime Family (F)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "slime-f",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 11,
                "FamilyId": 1,
                "RankId": 1,
                "Number": null,
                "Name": "Slime Family (G)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "slime-g",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 18,
                "FamilyId": 1,
                "RankId": 8,
                "Number": null,
                "Name": "Slime Family (S)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "slime-s",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 19,
                "FamilyId": 1,
                "RankId": 9,
                "Number": null,
                "Name": "Slime Family (X)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "slime-x",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 241,
                "FamilyId": 1,
                "RankId": 2,
                "Number": 15,
                "Name": "Slime Knight",
                "JapaneseName": "スライムナイト",
                "FrenchName": "Monte-gluant",
                "Identifier": "slime-knight",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1320,
                "MaxMP": 410,
                "MaxAtt": 580,
                "MaxDef": 590,
                "MaxAgi": 470,
                "MaxWis": 520,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 346,
                "FamilyId": 1,
                "RankId": 6,
                "Number": 56,
                "Name": "Slime Snack",
                "JapaneseName": "だんごスライム",
                "FrenchName": "Gluocube",
                "Identifier": "slime-snack",
                "HP": 3,
                "MP": 2,
                "Att": 2,
                "Def": 4,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1400,
                "MaxMP": 380,
                "MaxAtt": 500,
                "MaxDef": 630,
                "MaxAgi": 430,
                "MaxWis": 430,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 243,
                "FamilyId": 1,
                "RankId": 2,
                "Number": 14,
                "Name": "Slime Stack",
                "JapaneseName": "スライムタワー",
                "FrenchName": "Aggluantin",
                "Identifier": "slime-stack",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 390,
                "MaxAtt": 570,
                "MaxDef": 510,
                "MaxAgi": 490,
                "MaxWis": 520,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 578,
                "FamilyId": 1,
                "RankId": 4,
                "Number": 37,
                "Name": "Slimecicle",
                "JapaneseName": "つららスライム",
                "FrenchName": "Stalagluant",
                "Identifier": "slimecicle",
                "HP": 2,
                "MP": 4,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1330,
                "MaxMP": 560,
                "MaxAtt": 510,
                "MaxDef": 580,
                "MaxAgi": 410,
                "MaxWis": 600,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 242,
                "FamilyId": 1,
                "RankId": 1,
                "Number": 9,
                "Name": "Slimeshroom",
                "JapaneseName": "マッシュスライム",
                "FrenchName": "Champigluant",
                "Identifier": "slimeshroom",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1400,
                "MaxMP": 380,
                "MaxAtt": 520,
                "MaxDef": 410,
                "MaxAgi": 480,
                "MaxWis": 510,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 350,
                "FamilyId": 1,
                "RankId": 7,
                "Number": 60,
                "Name": "Slionheart",
                "JapaneseName": "ゴッドライダー",
                "FrenchName": "Monte-gluancêtre",
                "Identifier": "slionheart",
                "HP": 3,
                "MP": 3,
                "Att": 4,
                "Def": 4,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1270,
                "MaxMP": 420,
                "MaxAtt": 630,
                "MaxDef": 590,
                "MaxAgi": 520,
                "MaxWis": 510,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 244,
                "FamilyId": 2,
                "RankId": 1,
                "Number": 67,
                "Name": "Small Fry",
                "JapaneseName": "ドラゴンキッズ",
                "FrenchName": "Souffleu",
                "Identifier": "small-fry",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 1,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1430,
                "MaxMP": 490,
                "MaxAtt": 540,
                "MaxDef": 350,
                "MaxAgi": 470,
                "MaxWis": 320,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 245,
                "FamilyId": 1,
                "RankId": 2,
                "Number": 13,
                "Name": "Snail Slime",
                "JapaneseName": "スライムカルゴ",
                "FrenchName": "Escargluant",
                "Identifier": "snail-slime",
                "HP": 2,
                "MP": 3,
                "Att": 1,
                "Def": 5,
                "Agi": 1,
                "Wis": 3,
                "MaxHP": 1410,
                "MaxMP": 470,
                "MaxAtt": 460,
                "MaxDef": 820,
                "MaxAgi": 210,
                "MaxWis": 630,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 414,
                "FamilyId": 3,
                "RankId": 8,
                "Number": 204,
                "Name": "Snipevine",
                "JapaneseName": "ロイヤルブルーム",
                "FrenchName": "Dangeronce",
                "Identifier": "snipevine",
                "HP": 4,
                "MP": 4,
                "Att": 2,
                "Def": 4,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1350,
                "MaxMP": 590,
                "MaxAtt": 450,
                "MaxDef": 610,
                "MaxAgi": 360,
                "MaxWis": 680,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 408,
                "FamilyId": 3,
                "RankId": 6,
                "Number": 197,
                "Name": "Snowbird",
                "JapaneseName": "ホークブリザード",
                "FrenchName": "Rapaglace",
                "Identifier": "snowbird",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1320,
                "MaxMP": 400,
                "MaxAtt": 570,
                "MaxDef": 440,
                "MaxAgi": 550,
                "MaxWis": 540,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 465,
                "FamilyId": 5,
                "RankId": 6,
                "Number": 343,
                "Name": "Snowgre",
                "JapaneseName": "スノーホムンクルス",
                "FrenchName": "Yépire",
                "Identifier": "snowgre",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1410,
                "MaxMP": 430,
                "MaxAtt": 540,
                "MaxDef": 610,
                "MaxAgi": 390,
                "MaxWis": 360,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 246,
                "FamilyId": 1,
                "RankId": 2,
                "Number": 12,
                "Name": "Snowmangler",
                "JapaneseName": "スノーム",
                "FrenchName": "Dangeleux",
                "Identifier": "snowmangler",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1370,
                "MaxMP": 480,
                "MaxAtt": 500,
                "MaxDef": 580,
                "MaxAgi": 390,
                "MaxWis": 580,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 247,
                "FamilyId": 7,
                "RankId": 1,
                "Number": 436,
                "Name": "Soft Serve Spook",
                "JapaneseName": "ホイップゴースト",
                "FrenchName": "Bat-beurre",
                "Identifier": "soft-serve-spook",
                "HP": 2,
                "MP": 2,
                "Att": 1,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1420,
                "MaxMP": 430,
                "MaxAtt": 440,
                "MaxDef": 530,
                "MaxAgi": 460,
                "MaxWis": 460,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 507,
                "FamilyId": 7,
                "RankId": 4,
                "Number": 459,
                "Name": "Soulspawn",
                "JapaneseName": "エビルスピリッツ",
                "FrenchName": "Grouillâme",
                "Identifier": "soulspawn",
                "HP": 2,
                "MP": 3,
                "Att": 1,
                "Def": 4,
                "Agi": 4,
                "Wis": 3,
                "MaxHP": 1300,
                "MaxMP": 470,
                "MaxAtt": 410,
                "MaxDef": 610,
                "MaxAgi": 580,
                "MaxWis": 640,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 581,
                "FamilyId": 7,
                "RankId": 5,
                "Number": 473,
                "Name": "Soy Soldier",
                "JapaneseName": "ソイソルジャー",
                "FrenchName": "Flageolaid",
                "Identifier": "soy-soldier",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 1,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 530,
                "MaxAtt": 610,
                "MaxDef": 330,
                "MaxAgi": 520,
                "MaxWis": 380,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 279,
                "FamilyId": 4,
                "RankId": 3,
                "Number": 227,
                "Name": "Spiked Hare",
                "JapaneseName": "アルミラージ",
                "FrenchName": "Lièvrecorne",
                "Identifier": "spiked-hare",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1310,
                "MaxMP": 300,
                "MaxAtt": 600,
                "MaxDef": 480,
                "MaxAgi": 640,
                "MaxWis": 400,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 386,
                "FamilyId": 3,
                "RankId": 4,
                "Number": 169,
                "Name": "Spinchilla",
                "JapaneseName": "うずしおキング",
                "FrenchName": "Glacyclone",
                "Identifier": "spinchilla",
                "HP": 3,
                "MP": 1,
                "Att": 2,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1370,
                "MaxMP": 320,
                "MaxAtt": 530,
                "MaxDef": 590,
                "MaxAgi": 505,
                "MaxWis": 440,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 248,
                "FamilyId": 1,
                "RankId": 3,
                "Number": 25,
                "Name": "Spiny Slime",
                "JapaneseName": "スピンスライム",
                "FrenchName": "Gluant piquant",
                "Identifier": "spiny-slime",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 450,
                "MaxAtt": 610,
                "MaxDef": 540,
                "MaxAgi": 420,
                "MaxWis": 410,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 249,
                "FamilyId": 5,
                "RankId": 1,
                "Number": 282,
                "Name": "Spitnik",
                "JapaneseName": "シャイニング",
                "FrenchName": "Spitnik",
                "Identifier": "spitnik",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1340,
                "MaxMP": 480,
                "MaxAtt": 590,
                "MaxDef": 570,
                "MaxAgi": 490,
                "MaxWis": 330,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 250,
                "FamilyId": 2,
                "RankId": 2,
                "Number": 81,
                "Name": "Spitzfire",
                "JapaneseName": "ワイバーンドッグ",
                "FrenchName": "Dracabot",
                "Identifier": "spitzfire",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1330,
                "MaxMP": 330,
                "MaxAtt": 660,
                "MaxDef": 490,
                "MaxAgi": 520,
                "MaxWis": 400,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 292,
                "FamilyId": 4,
                "RankId": 3,
                "Number": 232,
                "Name": "Splatypunk",
                "JapaneseName": "ダックスビル",
                "FrenchName": "Ornitro",
                "Identifier": "splatypunk",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1380,
                "MaxMP": 340,
                "MaxAtt": 550,
                "MaxDef": 520,
                "MaxAgi": 430,
                "MaxWis": 560,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 322,
                "FamilyId": 1,
                "RankId": 3,
                "Number": 21,
                "Name": "Sprite Bulb",
                "JapaneseName": "アラウネ",
                "FrenchName": "Malibulbe",
                "Identifier": "sprite-bulb",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 4,
                "Wis": 3,
                "MaxHP": 1280,
                "MaxMP": 550,
                "MaxAtt": 510,
                "MaxDef": 370,
                "MaxAgi": 600,
                "MaxWis": 640,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 251,
                "FamilyId": 2,
                "RankId": 3,
                "Number": 84,
                "Name": "Stabosaur",
                "JapaneseName": "ソードドラゴン",
                "FrenchName": "Surinosaure",
                "Identifier": "stabosaur",
                "HP": 2,
                "MP": 1,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1390,
                "MaxMP": 310,
                "MaxAtt": 580,
                "MaxDef": 460,
                "MaxAgi": 510,
                "MaxWis": 390,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 252,
                "FamilyId": 3,
                "RankId": 1,
                "Number": 135,
                "Name": "Stark Raven",
                "JapaneseName": "おおがらす",
                "FrenchName": "Corbarbac",
                "Identifier": "stark-raven",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1300,
                "MaxMP": 410,
                "MaxAtt": 560,
                "MaxDef": 590,
                "MaxAgi": 550,
                "MaxWis": 480,
                "Trivia": "These creepy corvids can't resist scooping up skulls from ancient battlefields. Fledgling ravens like to clamber through the eye-holes to hide from predators.",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 446,
                "FamilyId": 5,
                "RankId": 4,
                "Number": 317,
                "Name": "Stone Golem",
                "JapaneseName": "ストーンマン",
                "FrenchName": "Golem de pierre",
                "Identifier": "stone-golem",
                "HP": 3,
                "MP": 2,
                "Att": 2,
                "Def": 4,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1400,
                "MaxMP": 330,
                "MaxAtt": 550,
                "MaxDef": 680,
                "MaxAgi": 390,
                "MaxWis": 410,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 493,
                "FamilyId": 6,
                "RankId": 6,
                "Number": 412,
                "Name": "Stout Troll",
                "JapaneseName": "トロルボンバー",
                "FrenchName": "Gigatroll",
                "Identifier": "stout-troll",
                "HP": 4,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 1,
                "MaxHP": 1420,
                "MaxMP": 310,
                "MaxAtt": 670,
                "MaxDef": 340,
                "MaxAgi": 490,
                "MaxWis": 250,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 253,
                "FamilyId": 5,
                "RankId": 1,
                "Number": 281,
                "Name": "String Fella",
                "JapaneseName": "くみひもこぞう",
                "FrenchName": "Scoubidouille",
                "Identifier": "string-fella",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1320,
                "MaxMP": 420,
                "MaxAtt": 580,
                "MaxDef": 390,
                "MaxAgi": 540,
                "MaxWis": 570,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 254,
                "FamilyId": 7,
                "RankId": 1,
                "Number": 432,
                "Name": "Stump Chump",
                "JapaneseName": "きりかぶおばけ",
                "FrenchName": "Souche louche",
                "Identifier": "stump-chump",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1360,
                "MaxMP": 460,
                "MaxAtt": 580,
                "MaxDef": 590,
                "MaxAgi": 460,
                "MaxWis": 330,
                "Trivia": "The tragic remains of chopped-down trees whose deep-seated malice has made them morph into monsters. They attack travellers who try to sit on them, sucking out all their nutrients before discarding the husk.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 256,
                "FamilyId": 6,
                "RankId": 2,
                "Number": 365,
                "Name": "Succubat",
                "JapaneseName": "くらやみハーピー",
                "FrenchName": "Suce-sang",
                "Identifier": "succubat",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 3,
                "MaxHP": 1310,
                "MaxMP": 490,
                "MaxAtt": 510,
                "MaxDef": 390,
                "MaxAgi": 600,
                "MaxWis": 560,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 257,
                "FamilyId": 3,
                "RankId": 2,
                "Number": 147,
                "Name": "Suckling Ocker",
                "JapaneseName": "オクトリーチ",
                "FrenchName": "Octopoupon",
                "Identifier": "suckling-ocker",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1400,
                "MaxMP": 420,
                "MaxAtt": 600,
                "MaxDef": 407,
                "MaxAgi": 433,
                "MaxWis": 410,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 469,
                "FamilyId": 6,
                "RankId": 3,
                "Number": 378,
                "Name": "Sugar Baddie",
                "JapaneseName": "スイーツまじん",
                "FrenchName": "Mastoque",
                "Identifier": "sugar-baddie",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 1,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1350,
                "MaxMP": 530,
                "MaxAtt": 610,
                "MaxDef": 340,
                "MaxAgi": 420,
                "MaxWis": 570,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 304,
                "FamilyId": 1,
                "RankId": 3,
                "Number": 23,
                "Name": "Sugarstar Slime",
                "JapaneseName": "こんぺいとう",
                "FrenchName": "Slurperstar",
                "Identifier": "sugarstar-slime",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 4,
                "Wis": 3,
                "MaxHP": 1280,
                "MaxMP": 420,
                "MaxAtt": 480,
                "MaxDef": 490,
                "MaxAgi": 640,
                "MaxWis": 630,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 258,
                "FamilyId": 4,
                "RankId": 2,
                "Number": 223,
                "Name": "Sunset Sultan",
                "JapaneseName": "ひぐれバット",
                "FrenchName": "Sultant vespéral",
                "Identifier": "sunset-sultan",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 430,
                "MaxAtt": 590,
                "MaxDef": 500,
                "MaxAgi": 430,
                "MaxWis": 490,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 352,
                "FamilyId": 1,
                "RankId": 7,
                "Number": 62,
                "Name": "Superior Slime",
                "JapaneseName": "マスタースライム",
                "FrenchName": "Gluant supérieur",
                "Identifier": "superior-slime",
                "HP": 3,
                "MP": 2,
                "Att": 2,
                "Def": 3,
                "Agi": 4,
                "Wis": 3,
                "MaxHP": 1350,
                "MaxMP": 330,
                "MaxAtt": 480,
                "MaxDef": 480,
                "MaxAgi": 580,
                "MaxWis": 570,
                "Trivia": null,
                "EggTypeId": 4,
                "Notes": null
              },
              {
                "MonsterId": 418,
                "FamilyId": 4,
                "RankId": 4,
                "Number": 245,
                "Name": "Sweaty Yeti",
                "JapaneseName": "デザートゴースト",
                "FrenchName": "Yéti des sables",
                "Identifier": "sweaty-yeti",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1410,
                "MaxMP": 350,
                "MaxAtt": 640,
                "MaxDef": 520,
                "MaxAgi": 380,
                "MaxWis": 350,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 483,
                "FamilyId": 6,
                "RankId": 5,
                "Number": 399,
                "Name": "Swingre",
                "JapaneseName": "てっきゅうまじん",
                "FrenchName": "Fléogre",
                "Identifier": "swingre",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1430,
                "MaxMP": 310,
                "MaxAtt": 590,
                "MaxDef": 620,
                "MaxAgi": 400,
                "MaxWis": 270,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 435,
                "FamilyId": 4,
                "RankId": 6,
                "Number": 270,
                "Name": "Tantamount",
                "JapaneseName": "れんごく天馬",
                "FrenchName": "Tempétalon",
                "Identifier": "tantamount",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1370,
                "MaxMP": 350,
                "MaxAtt": 560,
                "MaxDef": 510,
                "MaxAgi": 470,
                "MaxWis": 500,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 396,
                "FamilyId": 3,
                "RankId": 5,
                "Number": 179,
                "Name": "Tartarus Eagle",
                "JapaneseName": "アンズー",
                "FrenchName": "Busard bizarre",
                "Identifier": "tartarus-eagle",
                "HP": 2,
                "MP": 3,
                "Att": 3,
                "Def": 3,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1280,
                "MaxMP": 430,
                "MaxAtt": 590,
                "MaxDef": 550,
                "MaxAgi": 600,
                "MaxWis": 420,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 259,
                "FamilyId": 6,
                "RankId": 1,
                "Number": 360,
                "Name": "Teeny Sanguini",
                "JapaneseName": "モーモン",
                "FrenchName": "Sanguini vache",
                "Identifier": "teeny-sanguini",
                "HP": 1,
                "MP": 3,
                "Att": 1,
                "Def": 2,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1300,
                "MaxMP": 500,
                "MaxAtt": 440,
                "MaxDef": 470,
                "MaxAgi": 680,
                "MaxWis": 490,
                "Trivia": "Baby monsters known for their distinctive bovine markings. Considered to be fully-grown once the black fur grows out, replaced entirely with a ravishing shade of rose pink.",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 607,
                "FamilyId": 3,
                "RankId": 7,
                "Number": 199,
                "Name": "Tentacular",
                "JapaneseName": "クラーゴン",
                "FrenchName": "Tentapieuvre",
                "Identifier": "tentacular",
                "HP": 4,
                "MP": 2,
                "Att": 4,
                "Def": 1,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1450,
                "MaxMP": 320,
                "MaxAtt": 660,
                "MaxDef": 260,
                "MaxAgi": 420,
                "MaxWis": 360,
                "Trivia": null,
                "EggTypeId": 4,
                "Notes": null
              },
              {
                "MonsterId": 630,
                "FamilyId": 8,
                "RankId": 9,
                "Number": 520,
                "Name": "The Almighty",
                "JapaneseName": "神さま",
                "FrenchName": "Tout-puissant",
                "Identifier": "the-almighty",
                "HP": 4,
                "MP": 4,
                "Att": 3,
                "Def": 3,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1330,
                "MaxMP": 470,
                "MaxAtt": 520,
                "MaxDef": 470,
                "MaxAgi": 470,
                "MaxWis": 660,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 504,
                "FamilyId": 6,
                "RankId": 8,
                "Number": 427,
                "Name": "The Darkling",
                "JapaneseName": "邪神の子",
                "FrenchName": "Scion de l'Ombre",
                "Identifier": "the-darkling",
                "HP": 3,
                "MP": 4,
                "Att": 4,
                "Def": 2,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1240,
                "MaxMP": 600,
                "MaxAtt": 680,
                "MaxDef": 330,
                "MaxAgi": 510,
                "MaxWis": 630,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 379,
                "FamilyId": 2,
                "RankId": 7,
                "Number": 127,
                "Name": "The Dragonlord",
                "JapaneseName": "りゅうおう",
                "FrenchName": "Lordraco",
                "Identifier": "the-dragonlord",
                "HP": 3,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1340,
                "MaxMP": 490,
                "MaxAtt": 500,
                "MaxDef": 440,
                "MaxAgi": 490,
                "MaxWis": 630,
                "Trivia": null,
                "EggTypeId": 4,
                "Notes": null
              },
              {
                "MonsterId": 482,
                "FamilyId": 6,
                "RankId": 5,
                "Number": 397,
                "Name": "The Time Being",
                "JapaneseName": "タイムマスター",
                "FrenchName": "Titemps",
                "Identifier": "the-time-being",
                "HP": 2,
                "MP": 4,
                "Att": 1,
                "Def": 2,
                "Agi": 2,
                "Wis": 5,
                "MaxHP": 1340,
                "MaxMP": 650,
                "MaxAtt": 380,
                "MaxDef": 350,
                "MaxAgi": 480,
                "MaxWis": 820,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 609,
                "FamilyId": 5,
                "RankId": 7,
                "Number": 348,
                "Name": "The Trauminator",
                "JapaneseName": "Sキラーマシン",
                "FrenchName": "Tauminator",
                "Identifier": "the-trauminator",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 5,
                "Agi": 4,
                "Wis": 3,
                "MaxHP": 1230,
                "MaxMP": 360,
                "MaxAtt": 580,
                "MaxDef": 710,
                "MaxAgi": 590,
                "MaxWis": 570,
                "Trivia": null,
                "EggTypeId": 4,
                "Notes": null
              },
              {
                "MonsterId": 598,
                "FamilyId": 4,
                "RankId": 6,
                "Number": 265,
                "Name": "Tigergram",
                "JapaneseName": "とうだいタイガー",
                "FrenchName": "Tigroar",
                "Identifier": "tigergram",
                "HP": 2,
                "MP": 2,
                "Att": 4,
                "Def": 3,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1310,
                "MaxMP": 370,
                "MaxAtt": 650,
                "MaxDef": 490,
                "MaxAgi": 540,
                "MaxWis": 420,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 260,
                "FamilyId": 3,
                "RankId": 1,
                "Number": 145,
                "Name": "Toady",
                "JapaneseName": "フロッガー",
                "FrenchName": "Combatracien",
                "Identifier": "toady",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1400,
                "MaxMP": 340,
                "MaxAtt": 560,
                "MaxDef": 440,
                "MaxAgi": 505,
                "MaxWis": 390,
                "Trivia": "These ample amphibians might have mutated into mega-sized monsters, but they retain their original love for croaking out a tune. They like to put on evening concerts just after the rain lets up.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 485,
                "FamilyId": 6,
                "RankId": 5,
                "Number": 401,
                "Name": "Togre",
                "JapaneseName": "ネクロバルサ",
                "FrenchName": "Togre",
                "Identifier": "togre",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1370,
                "MaxMP": 450,
                "MaxAtt": 590,
                "MaxDef": 380,
                "MaxAgi": 400,
                "MaxWis": 610,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 261,
                "FamilyId": 2,
                "RankId": 3,
                "Number": 85,
                "Name": "Tortoceratops",
                "JapaneseName": "デンタザウルス",
                "FrenchName": "Tensiocératops",
                "Identifier": "tortoceratops",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 4,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 370,
                "MaxAtt": 560,
                "MaxDef": 690,
                "MaxAgi": 450,
                "MaxWis": 420,
                "Trivia": "",
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 576,
                "FamilyId": 7,
                "RankId": 4,
                "Number": 463,
                "Name": "Tortured Soul",
                "JapaneseName": "なげきの亡霊",
                "FrenchName": "Âme en peine",
                "Identifier": "tortured-soul",
                "HP": 3,
                "MP": 3,
                "Att": 1,
                "Def": 3,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1370,
                "MaxMP": 510,
                "MaxAtt": 320,
                "MaxDef": 520,
                "MaxAgi": 540,
                "MaxWis": 670,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 572,
                "FamilyId": 3,
                "RankId": 3,
                "Number": 166,
                "Name": "Tree Feller",
                "JapaneseName": "ヘルボックル",
                "FrenchName": "Tailletron",
                "Identifier": "tree-feller",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 4,
                "Wis": 2,
                "MaxHP": 1320,
                "MaxMP": 430,
                "MaxAtt": 530,
                "MaxDef": 500,
                "MaxAgi": 600,
                "MaxWis": 430,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 505,
                "FamilyId": 7,
                "RankId": 3,
                "Number": 451,
                "Name": "Treeface",
                "JapaneseName": "じんめんじゅ",
                "FrenchName": "Tronc-bine",
                "Identifier": "treeface",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1320,
                "MaxMP": 430,
                "MaxAtt": 530,
                "MaxDef": 520,
                "MaxAgi": 480,
                "MaxWis": 650,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 566,
                "FamilyId": 7,
                "RankId": 5,
                "Number": 470,
                "Name": "Treevil",
                "JapaneseName": "ウドラー",
                "FrenchName": "Arbomination",
                "Identifier": "treevil",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1340,
                "MaxMP": 510,
                "MaxAtt": 490,
                "MaxDef": 590,
                "MaxAgi": 390,
                "MaxWis": 680,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 303,
                "FamilyId": 1,
                "RankId": 1,
                "Number": 524,
                "Name": "Triple Splatty",
                "JapaneseName": "バーガースライム",
                "FrenchName": null,
                "Identifier": "triple-splatty",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 390,
                "MaxAtt": 570,
                "MaxDef": 510,
                "MaxAgi": 490,
                "MaxWis": 520,
                "Trivia": "The ripe tomato slime, juicy burger slime and lightly toasted bun slime are a match made in slime heaven. They might look like a tempting meal in waiting, but they don't appreciate being bitten.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 384,
                "FamilyId": 2,
                "RankId": 8,
                "Number": 132,
                "Name": "True Dragonlord",
                "JapaneseName": "竜王",
                "FrenchName": "Lordragon",
                "Identifier": "true-dragonlord",
                "HP": 3,
                "MP": 2,
                "Att": 4,
                "Def": 5,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1290,
                "MaxMP": 340,
                "MaxAtt": 610,
                "MaxDef": 650,
                "MaxAgi": 460,
                "MaxWis": 610,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 600,
                "FamilyId": 3,
                "RankId": 6,
                "Number": 192,
                "Name": "Tuffpoise",
                "JapaneseName": "ニードルフィン",
                "FrenchName": "Globa",
                "Identifier": "tuffpoise",
                "HP": 2,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 4,
                "Wis": 4,
                "MaxHP": 1310,
                "MaxMP": 420,
                "MaxAtt": 530,
                "MaxDef": 380,
                "MaxAgi": 560,
                "MaxWis": 680,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 397,
                "FamilyId": 3,
                "RankId": 5,
                "Number": 181,
                "Name": "Tufty Tot",
                "JapaneseName": "ケセランパセラン",
                "FrenchName": "Étoupet",
                "Identifier": "tufty-tot",
                "HP": 2,
                "MP": 4,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1310,
                "MaxMP": 570,
                "MaxAtt": 470,
                "MaxDef": 360,
                "MaxAgi": 540,
                "MaxWis": 710,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 577,
                "FamilyId": 2,
                "RankId": 4,
                "Number": 94,
                "Name": "Tundragster",
                "JapaneseName": "せつげんりゅう",
                "FrenchName": "Frigonosaure",
                "Identifier": "tundragster",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1420,
                "MaxMP": 330,
                "MaxAtt": 600,
                "MaxDef": 460,
                "MaxAgi": 490,
                "MaxWis": 250,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 393,
                "FamilyId": 3,
                "RankId": 4,
                "Number": 176,
                "Name": "Tuskateer",
                "JapaneseName": "トドマン",
                "FrenchName": "Misamorse",
                "Identifier": "tuskateer",
                "HP": 3,
                "MP": 1,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1410,
                "MaxMP": 280,
                "MaxAtt": 540,
                "MaxDef": 530,
                "MaxAgi": 480,
                "MaxWis": 410,
                "Trivia": null,
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 621,
                "FamilyId": 2,
                "RankId": 5,
                "Number": 105,
                "Name": "Tyrannoceratops",
                "JapaneseName": "バザックス",
                "FrenchName": "Tyrannocératops",
                "Identifier": "tyrannoceratops",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 4,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1400,
                "MaxMP": 390,
                "MaxAtt": 560,
                "MaxDef": 660,
                "MaxAgi": 390,
                "MaxWis": 350,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 468,
                "FamilyId": 5,
                "RankId": 8,
                "Number": 351,
                "Name": "Überkilling Machine",
                "JapaneseName": "キラーマジンガ",
                "FrenchName": "Mékanocinglé",
                "Identifier": "uberkilling-machine",
                "HP": 4,
                "MP": 2,
                "Att": 4,
                "Def": 5,
                "Agi": 3,
                "Wis": 1,
                "MaxHP": 1370,
                "MaxMP": 290,
                "MaxAtt": 630,
                "MaxDef": 650,
                "MaxAgi": 500,
                "MaxWis": 220,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 531,
                "FamilyId": 7,
                "RankId": 7,
                "Number": 495,
                "Name": "Umbra",
                "JapaneseName": "まおうのかげ",
                "FrenchName": "Revenant",
                "Identifier": "umbra",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1340,
                "MaxMP": 410,
                "MaxAtt": 560,
                "MaxDef": 410,
                "MaxAgi": 480,
                "MaxWis": 640,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 77,
                "FamilyId": 7,
                "RankId": 7,
                "Number": null,
                "Name": "Undead Family (A)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "undead-a",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 70,
                "FamilyId": 7,
                "RankId": 10,
                "Number": null,
                "Name": "Undead Family (Any)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "undead-any",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 76,
                "FamilyId": 7,
                "RankId": 6,
                "Number": null,
                "Name": "Undead Family (B)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "undead-b",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 75,
                "FamilyId": 7,
                "RankId": 5,
                "Number": null,
                "Name": "Undead Family (C)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "undead-c",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 74,
                "FamilyId": 7,
                "RankId": 4,
                "Number": null,
                "Name": "Undead Family (D)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "undead-d",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 73,
                "FamilyId": 7,
                "RankId": 3,
                "Number": null,
                "Name": "Undead Family (E)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "undead-e",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 72,
                "FamilyId": 7,
                "RankId": 2,
                "Number": null,
                "Name": "Undead Family (F)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "undead-f",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 71,
                "FamilyId": 7,
                "RankId": 1,
                "Number": null,
                "Name": "Undead Family (G)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "undead-g",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 78,
                "FamilyId": 7,
                "RankId": 8,
                "Number": null,
                "Name": "Undead Family (S)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "undead-s",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 79,
                "FamilyId": 7,
                "RankId": 9,
                "Number": null,
                "Name": "Undead Family (X)",
                "JapaneseName": null,
                "FrenchName": null,
                "Identifier": "undead-x",
                "HP": null,
                "MP": null,
                "Att": null,
                "Def": null,
                "Agi": null,
                "Wis": null,
                "MaxHP": null,
                "MaxMP": null,
                "MaxAtt": null,
                "MaxDef": null,
                "MaxAgi": null,
                "MaxWis": null,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 320,
                "FamilyId": 4,
                "RankId": 3,
                "Number": 230,
                "Name": "Ursa Major",
                "JapaneseName": "グリズリー",
                "FrenchName": "Plantigrrrade",
                "Identifier": "ursa-major",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 1,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 370,
                "MaxAtt": 610,
                "MaxDef": 320,
                "MaxAgi": 550,
                "MaxWis": 490,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 596,
                "FamilyId": 4,
                "RankId": 6,
                "Number": 264,
                "Name": "Ursa Mega",
                "JapaneseName": "ダースリカント",
                "FrenchName": "Ursa méga",
                "Identifier": "ursa-mega",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 4,
                "Wis": 3,
                "MaxHP": 1290,
                "MaxMP": 340,
                "MaxAtt": 640,
                "MaxDef": 460,
                "MaxAgi": 580,
                "MaxWis": 500,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 262,
                "FamilyId": 4,
                "RankId": 2,
                "Number": 219,
                "Name": "Vampire Cat",
                "JapaneseName": "キャットフライ",
                "FrenchName": "Chat vampire",
                "Identifier": "vampire-cat",
                "HP": 1,
                "MP": 2,
                "Att": 1,
                "Def": 2,
                "Agi": 4,
                "Wis": 3,
                "MaxHP": 1300,
                "MaxMP": 370,
                "MaxAtt": 450,
                "MaxDef": 430,
                "MaxAgi": 700,
                "MaxWis": 600,
                "Trivia": "",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 263,
                "FamilyId": 2,
                "RankId": 1,
                "Number": 69,
                "Name": "Vegandragora",
                "JapaneseName": "はなまきドラゴ",
                "FrenchName": "Dracorolle",
                "Identifier": "vegandragora",
                "HP": 1,
                "MP": 3,
                "Att": 3,
                "Def": 1,
                "Agi": 2,
                "Wis": 1,
                "MaxHP": 1360,
                "MaxMP": 570,
                "MaxAtt": 630,
                "MaxDef": 350,
                "MaxAgi": 450,
                "MaxWis": 380,
                "Trivia": "Dragons which live in harmony with herbs and flowers. Theey love nothing more than basking in the sun and will get together to lap up the sun's rays on summer days.",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 264,
                "FamilyId": 7,
                "RankId": 2,
                "Number": 439,
                "Name": "Walking Corpse",
                "JapaneseName": "くさった死体",
                "FrenchName": "Mort-vivant",
                "Identifier": "walking-corpse",
                "HP": 2,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1420,
                "MaxMP": 310,
                "MaxAtt": 620,
                "MaxDef": 480,
                "MaxAgi": 400,
                "MaxWis": 390,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 417,
                "FamilyId": 4,
                "RankId": 4,
                "Number": 244,
                "Name": "Warhog",
                "JapaneseName": "ソルジャーブル",
                "FrenchName": "Sanguinolier",
                "Identifier": "warhog",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 330,
                "MaxAtt": 640,
                "MaxDef": 510,
                "MaxAgi": 490,
                "MaxWis": 400,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 265,
                "FamilyId": 7,
                "RankId": 1,
                "Number": 430,
                "Name": "Wax Murderer",
                "JapaneseName": "おばけキャンドル",
                "FrenchName": "Tristecire",
                "Identifier": "wax-murderer",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1360,
                "MaxMP": 390,
                "MaxAtt": 510,
                "MaxDef": 600,
                "MaxAgi": 480,
                "MaxWis": 490,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 266,
                "FamilyId": 3,
                "RankId": 3,
                "Number": 163,
                "Name": "Weaken Beakon",
                "JapaneseName": "デッドペッカー",
                "FrenchName": "Altérapace",
                "Identifier": "weaken-beakon",
                "HP": 2,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1330,
                "MaxMP": 370,
                "MaxAtt": 630,
                "MaxDef": 460,
                "MaxAgi": 540,
                "MaxWis": 410,
                "Trivia": "",
                "EggTypeId": 2,
                "Notes": null
              },
              {
                "MonsterId": 267,
                "FamilyId": 4,
                "RankId": 2,
                "Number": 221,
                "Name": "Weartiger",
                "JapaneseName": "とらおとこ",
                "FrenchName": "Tigriff",
                "Identifier": "weartiger",
                "HP": 1,
                "MP": 1,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 320,
                "MaxAtt": 590,
                "MaxDef": 620,
                "MaxAgi": 460,
                "MaxWis": 500,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 300,
                "FamilyId": 5,
                "RankId": 3,
                "Number": 301,
                "Name": "Well Wisher",
                "JapaneseName": "いどまじん",
                "FrenchName": "Puits-sang",
                "Identifier": "well-wisher",
                "HP": 3,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1420,
                "MaxMP": 340,
                "MaxAtt": 530,
                "MaxDef": 410,
                "MaxAgi": 440,
                "MaxWis": 530,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 268,
                "FamilyId": 6,
                "RankId": 2,
                "Number": 367,
                "Name": "Whizzard",
                "JapaneseName": "コンジャラー",
                "FrenchName": "Marcagicien",
                "Identifier": "whizzard",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 3,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1310,
                "MaxMP": 550,
                "MaxAtt": 520,
                "MaxDef": 550,
                "MaxAgi": 460,
                "MaxWis": 600,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 556,
                "FamilyId": 7,
                "RankId": 6,
                "Number": 491,
                "Name": "Wight King",
                "JapaneseName": "ワイトキング",
                "FrenchName": "Roi maudit",
                "Identifier": "wight-king",
                "HP": 2,
                "MP": 4,
                "Att": 1,
                "Def": 3,
                "Agi": 4,
                "Wis": 4,
                "MaxHP": 1310,
                "MaxMP": 620,
                "MaxAtt": 320,
                "MaxDef": 500,
                "MaxAgi": 610,
                "MaxWis": 680,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 325,
                "FamilyId": 1,
                "RankId": 4,
                "Number": 32,
                "Name": "Wild Slime",
                "JapaneseName": "スライムファング",
                "FrenchName": "Gluant de crin",
                "Identifier": "wild-slime",
                "HP": 3,
                "MP": 1,
                "Att": 3,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1400,
                "MaxMP": 270,
                "MaxAtt": 660,
                "MaxDef": 400,
                "MaxAgi": 440,
                "MaxWis": 430,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 102,
                "FamilyId": 1,
                "RankId": 1,
                "Number": 6,
                "Name": "Wing Slime",
                "JapaneseName": "はねスライム",
                "FrenchName": "Slurpillon",
                "Identifier": "wing-slime",
                "HP": 1,
                "MP": 3,
                "Att": 2,
                "Def": 1,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1320,
                "MaxMP": 480,
                "MaxAtt": 540,
                "MaxDef": 330,
                "MaxAgi": 600,
                "MaxWis": 530,
                "Trivia": "Slimes which sprouted wings aftrer dreaming of soaring through the sky. Their wings double up as a snug sleeping bag at night.",
                "EggTypeId": 1,
                "Notes": null
              },
              {
                "MonsterId": 269,
                "FamilyId": 6,
                "RankId": 1,
                "Number": 352,
                "Name": "Winky",
                "JapaneseName": "おおめだま",
                "FrenchName": "Clindœil",
                "Identifier": "winky",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1340,
                "MaxMP": 420,
                "MaxAtt": 560,
                "MaxDef": 520,
                "MaxAgi": 500,
                "MaxWis": 480,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 270,
                "FamilyId": 3,
                "RankId": 1,
                "Number": 142,
                "Name": "Woebergine",
                "JapaneseName": "ナスビナーラ",
                "FrenchName": "Colèrgine",
                "Identifier": "woebergine",
                "HP": 1,
                "MP": 4,
                "Att": 1,
                "Def": 2,
                "Agi": 2,
                "Wis": 2,
                "MaxHP": 1350,
                "MaxMP": 610,
                "MaxAtt": 490,
                "MaxDef": 440,
                "MaxAgi": 460,
                "MaxWis": 550,
                "Trivia": "These adorable vegetable-based monsters are proud of their ability to cut some rug. Any travaeller straying into their terrain should be prepared to see them strut their stuff.",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 490,
                "FamilyId": 6,
                "RankId": 6,
                "Number": 407,
                "Name": "Wrecktor",
                "JapaneseName": "あくましんかん",
                "FrenchName": "Cyclomage",
                "Identifier": "wrecktor",
                "HP": 3,
                "MP": 3,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1370,
                "MaxMP": 480,
                "MaxAtt": 470,
                "MaxDef": 420,
                "MaxAgi": 450,
                "MaxWis": 680,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 381,
                "FamilyId": 2,
                "RankId": 8,
                "Number": 129,
                "Name": "Wyrmhole Dragon",
                "JapaneseName": "じげんりゅう",
                "FrenchName": "Dragon du temps",
                "Identifier": "wyrmhole-dragon",
                "HP": 3,
                "MP": 3,
                "Att": 3,
                "Def": 3,
                "Agi": 4,
                "Wis": 4,
                "MaxHP": 1250,
                "MaxMP": 390,
                "MaxAtt": 580,
                "MaxDef": 490,
                "MaxAgi": 580,
                "MaxWis": 700,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 277,
                "FamilyId": 2,
                "RankId": 3,
                "Number": 82,
                "Name": "Wyrtle",
                "JapaneseName": "ガメゴン",
                "FrenchName": "Tortugon",
                "Identifier": "wyrtle",
                "HP": 1,
                "MP": 2,
                "Att": 2,
                "Def": 4,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1300,
                "MaxMP": 370,
                "MaxAtt": 580,
                "MaxDef": 670,
                "MaxAgi": 400,
                "MaxWis": 700,
                "Trivia": "",
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 362,
                "FamilyId": 2,
                "RankId": 5,
                "Number": 101,
                "Name": "Wyrtoise",
                "JapaneseName": "ガメゴンロード",
                "FrenchName": "Dracarapace",
                "Identifier": "wyrtoise",
                "HP": 2,
                "MP": 2,
                "Att": 2,
                "Def": 4,
                "Agi": 2,
                "Wis": 4,
                "MaxHP": 1280,
                "MaxMP": 350,
                "MaxAtt": 550,
                "MaxDef": 660,
                "MaxAgi": 470,
                "MaxWis": 730,
                "Trivia": null,
                "EggTypeId": 3,
                "Notes": null
              },
              {
                "MonsterId": 361,
                "FamilyId": 2,
                "RankId": 4,
                "Number": 99,
                "Name": "Wyvern",
                "JapaneseName": "ライバーン",
                "FrenchName": "Wyverne",
                "Identifier": "wyvern",
                "HP": 3,
                "MP": 2,
                "Att": 3,
                "Def": 2,
                "Agi": 3,
                "Wis": 2,
                "MaxHP": 1380,
                "MaxMP": 340,
                "MaxAtt": 580,
                "MaxDef": 480,
                "MaxAgi": 510,
                "MaxWis": 380,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 627,
                "FamilyId": 2,
                "RankId": 9,
                "Number": 133,
                "Name": "Xenlon",
                "JapaneseName": "しんりゅう",
                "FrenchName": "Xenlon",
                "Identifier": "xenlon",
                "HP": 4,
                "MP": 2,
                "Att": 4,
                "Def": 4,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1330,
                "MaxMP": 280,
                "MaxAtt": 620,
                "MaxDef": 560,
                "MaxAgi": 460,
                "MaxWis": 580,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 521,
                "FamilyId": 7,
                "RankId": 5,
                "Number": 477,
                "Name": "Zamtasm",
                "JapaneseName": "ドルマージュ",
                "FrenchName": "Feurfadet",
                "Identifier": "zamtasm",
                "HP": 2,
                "MP": 4,
                "Att": 2,
                "Def": 2,
                "Agi": 3,
                "Wis": 4,
                "MaxHP": 1320,
                "MaxMP": 550,
                "MaxAtt": 470,
                "MaxDef": 350,
                "MaxAgi": 530,
                "MaxWis": 720,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 389,
                "FamilyId": 3,
                "RankId": 4,
                "Number": 172,
                "Name": "Zaptile",
                "JapaneseName": "サンダーフロッグ",
                "FrenchName": "Gaizard",
                "Identifier": "zaptile",
                "HP": 3,
                "MP": 2,
                "Att": 2,
                "Def": 2,
                "Agi": 2,
                "Wis": 3,
                "MaxHP": 1390,
                "MaxMP": 390,
                "MaxAtt": 530,
                "MaxDef": 450,
                "MaxAgi": 460,
                "MaxWis": 520,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              },
              {
                "MonsterId": 631,
                "FamilyId": 8,
                "RankId": 9,
                "Number": 521,
                "Name": "Zoma",
                "JapaneseName": "ゾーマ",
                "FrenchName": "Zoma",
                "Identifier": "zoma",
                "HP": 4,
                "MP": 4,
                "Att": 3,
                "Def": 5,
                "Agi": 3,
                "Wis": 5,
                "MaxHP": 1270,
                "MaxMP": 520,
                "MaxAtt": 500,
                "MaxDef": 600,
                "MaxAgi": 470,
                "MaxWis": 760,
                "Trivia": null,
                "EggTypeId": null,
                "Notes": null
              }
            ]
            """;

        /// <summary>
        /// Name of the location in which an egg grade is unlocked.
        /// </summary>
        public const string EggGradeUnlockJsonString = """
                        [
              {
                "grade": "White",
                "unlock_location": "Circle of Fortitude - Middle Echelon"
              },
              {
                "grade": "Silver",
                "unlock_location": "Circle of Fortitude - Middle Echelon"
              },
              {
                "grade": "Gold",
                "unlock_location": "Cradle of Corruption - Middle Level"
              },
              {
                "grade": "Rainbow",
                "unlock_location": "Circle of Caprice - Upper Echelon"
              },
              {
                "grade": "Rainbow - Post Game Only",
                "unlock_location": "The Whispwoods"
              }
            ]
            
            """;

        /// <summary>
        /// Names and unlock orders of every progression level in the game.
        /// </summary>
        public const string LocationProgressionJsonString = """
                        [
              {
                "location": "Terrestria",
                "unlock_order": 1,
                "circle": null,
                "echelon": null
              },
              {
                "location": "Circle of Conquest - Lower Echelon",
                "unlock_order": 2,
                "circle": "Conquest",
                "echelon": "Lower"
              },
              {
                "location": "Circle of Temper - Lower Echelon",
                "unlock_order": 3,
                "circle": "Temper",
                "echelon": "Lower"
              },
              {
                "location": "Caverns of Conflagration",
                "unlock_order": 4,
                "circle": "Temper",
                "echelon": "Lower"
              },
              {
                "location": "Circle of Indulgence - Lower Echelon",
                "unlock_order": 5,
                "circle": "Indulgence",
                "echelon": "Lower"
              },
              {
                "location": "Hotcake Heap",
                "unlock_order": 6,
                "circle": "Indulgence",
                "echelon": "Lower"
              },
              {
                "location": "Circle of Caprice - Lower Echelon",
                "unlock_order": 7,
                "circle": "Caprice",
                "echelon": "Lower"
              },
              {
                "location": "Gleaming Grotto",
                "unlock_order": 8,
                "circle": "Caprice",
                "echelon": "Lower"
              },
              {
                "location": "Circle of Fortitude - Lower Echelon",
                "unlock_order": 9,
                "circle": "Fortitude",
                "echelon": "Lower"
              },
              {
                "location": "The Watchtower",
                "unlock_order": 10,
                "circle": "Fortitude",
                "echelon": "Lower"
              },
              {
                "location": "Cradle of Corruption - Lower Level",
                "unlock_order": 11,
                "circle": null,
                "echelon": "Lower"
              },
              {
                "location": "Circle of Fortitude - Middle Echelon",
                "unlock_order": 12,
                "circle": "Fortitude",
                "echelon": "Middle"
              },
              {
                "location": "Fort Nox",
                "unlock_order": 13,
                "circle": "Fortitude",
                "echelon": "Middle"
              },
              {
                "location": "Circle of Temper - Middle Echelon",
                "unlock_order": 14,
                "circle": "Temper",
                "echelon": "Middle"
              },
              {
                "location": "Sepulchre of Flames",
                "unlock_order": 15,
                "circle": "Temper",
                "echelon": "Middle"
              },
              {
                "location": "Circle of Indulgence - Middle Echelon",
                "unlock_order": 16,
                "circle": "Indulgence",
                "echelon": "Middle"
              },
              {
                "location": "Desserted Dungeon",
                "unlock_order": 17,
                "circle": "Indulgence",
                "echelon": "Middle"
              },
              {
                "location": "Circle of Caprice - Middle Echelon",
                "unlock_order": 18,
                "circle": "Caprice",
                "echelon": "Middle"
              },
              {
                "location": "House of Shifting Sands",
                "unlock_order": 19,
                "circle": "Caprice",
                "echelon": "Middle"
              },
              {
                "location": "Circle of Conquest - Middle Echelon",
                "unlock_order": 20,
                "circle": "Conquest",
                "echelon": "Middle"
              },
              {
                "location": "Grimglow Cave",
                "unlock_order": 21,
                "circle": "Conquest",
                "echelon": "Middle"
              },
              {
                "location": "Cradle of Corruption - Middle Level",
                "unlock_order": 22,
                "circle": null,
                "echelon": "Middle"
              },
              {
                "location": "Circle of Temper - Upper Echelon",
                "unlock_order": 23,
                "circle": "Temper",
                "echelon": "Upper"
              },
              {
                "location": "Dragonspate",
                "unlock_order": 24,
                "circle": "Temper",
                "echelon": "Upper"
              },
              {
                "location": "Circle of Indulgence - Upper Echelon",
                "unlock_order": 25,
                "circle": "Indulgence",
                "echelon": "Upper"
              },
              {
                "location": "Battenburg",
                "unlock_order": 26,
                "circle": "Indulgence",
                "echelon": "Upper"
              },
              {
                "location": "Circle of Fortitude - Upper Echelon",
                "unlock_order": 27,
                "circle": "Fortitude",
                "echelon": "Upper"
              },
              {
                "location": "Barbatos's Bastion",
                "unlock_order": 28,
                "circle": "Fortitude",
                "echelon": "Upper"
              },
              {
                "location": "Cradle of Corruption - Upper Level",
                "unlock_order": 29,
                "circle": null,
                "echelon": "Upper"
              },
              {
                "location": "Circle of Caprice - Upper Echelon",
                "unlock_order": 30,
                "circle": "Caprice",
                "echelon": "Upper"
              },
              {
                "location": "Aamon's Sanctum",
                "unlock_order": 31,
                "circle": "Caprice",
                "echelon": "Upper"
              },
              {
                "location": "Circle of Conquest - Upper Echelon",
                "unlock_order": 32,
                "circle": "Conquest",
                "echelon": "Upper"
              },
              {
                "location": "Conqueror's Keep",
                "unlock_order": 33,
                "circle": "Conquest",
                "echelon": "Upper"
              },
              {
                "location": "The Whispwoods",
                "unlock_order": 34,
                "circle": null,
                "echelon": null
              },
              {
                "location": "Terrestria - Forest",
                "unlock_order": 35,
                "circle": null,
                "echelon": null
              }
            ]
            
            """;

        /// <summary>
        /// Record that contains the deserialize EggGradeUnlock json data.
        /// </summary>
        /// <param name="Grade"></param>
        /// <param name="UnlockLocation"></param>
        public sealed record EggGradeUnlockJson(
           [property: JsonPropertyName("grade")] string Grade,
           [property: JsonPropertyName("unlock_location")] string UnlockLocation);

        /// <summary>
        /// Method that deserializes the EggGradeUnlock json data.
        /// </summary>
        /// <returns></returns>
        public static List<EggGradeUnlockJson> GetEggGradeUnlocksJson() => JsonSerializer.Deserialize<List<EggGradeUnlockJson>>(EggGradeUnlockJsonString) ?? [];

        /// <summary>
        /// Record that contains EggType json data.
        /// </summary>
        /// <param name="EggTypeId"></param>
        /// <param name="Name"></param>
        /// <param name="Identifier"></param>
        /// <param name="JapaneseName"></param>
        /// <param name="LowerEchelonChance"></param>
        /// <param name="MiddleEchelonChance"></param>
        /// <param name="UpperEchelonChance"></param>
        public sealed record EggTypeJson(int EggTypeId, string Name, string Identifier, string JapaneseName, double LowerEchelonChance, double MiddleEchelonChance, double UpperEchelonChance);

        /// <summary>
        /// Method that deserializes the EggType json data.
        /// </summary>
        /// <returns></returns>
        public static List<EggTypeJson> GetEggTypesJson() => JsonSerializer.Deserialize<List<EggTypeJson>>(EggTypeJsonString) ?? [];

        /// <summary>
        /// Record of LocationProgression json data.
        /// </summary>
        /// <param name="Location"></param>
        /// <param name="UnlockOrder"></param>
        /// <param name="Circle"></param>
        /// <param name="Echelon"></param>
        public sealed record LocationProgression(
            [property: JsonPropertyName("location")] string Location,
            [property: JsonPropertyName("unlock_order")] int UnlockOrder,
            [property: JsonPropertyName("circle")] string? Circle,
            [property: JsonPropertyName("echelon")] string? Echelon);

        /// <summary>
        /// Method for deserializing LocationProgression json data.
        /// </summary>
        /// <returns></returns>
        public static List<LocationProgression> GetLocationProgressionsJson() => JsonSerializer.Deserialize<List<LocationProgression>>(LocationProgressionJsonString) ?? [];

        /// <summary>
        /// Record that contains Monster json data.
        /// </summary>
        /// <param name="MonsterId"></param>
        /// <param name="FamilyId"></param>
        /// <param name="RankId"></param>
        /// <param name="Number"></param>
        /// <param name="Name"></param>
        /// <param name="JapaneseName"></param>
        /// <param name="FrenchName"></param>
        /// <param name="Identifier"></param>
        /// <param name="HP"></param>
        /// <param name="MP"></param>
        /// <param name="Att"></param>
        /// <param name="Def"></param>
        /// <param name="Agi"></param>
        /// <param name="Wis"></param>
        /// <param name="MaxHP"></param>
        /// <param name="MaxMP"></param>
        /// <param name="MaxAtt"></param>
        /// <param name="MaxDef"></param>
        /// <param name="MaxAgi"></param>
        /// <param name="MaxWis"></param>
        /// <param name="Trivia"></param>
        /// <param name="EggTypeId"></param>
        /// <param name="Notes"></param>
        public sealed record MonsterJson(
            int MonsterId,
            int FamilyId,
            int RankId,
            int? Number,
            string Name,
            string? JapaneseName,
            string? FrenchName,
            string Identifier,
            int? HP,
            int? MP,
            int? Att,
            int? Def,
            int? Agi,
            int? Wis,
            int? MaxHP,
            int? MaxMP,
            int? MaxAtt,
            int? MaxDef,
            int? MaxAgi,
            int? MaxWis,
            string? Trivia,
            int? EggTypeId,
            string? Notes);

        /// <summary>
        /// Method for deserializing Monster json data.
        /// </summary>
        /// <returns></returns>
        public static List<MonsterJson> GetMonstersJson() => JsonSerializer.Deserialize<List<MonsterJson>>(MonsterJsonString) ?? [];

        /// <summary>
        /// Record that contains Location json data.
        /// </summary>
        /// <param name="Location"></param>
        /// <param name="LocationIdentifier"></param>
        /// <param name="Seasons"></param>
        /// <param name="Weathers"></param>
        /// <param name="MiniBoss"></param>
        public sealed record LocationJson(
            [property: JsonPropertyName("location")] string Location,
            [property: JsonPropertyName("location_identifier")] string LocationIdentifier,
            [property: JsonPropertyName("seasons")] List<string> Seasons,
            [property: JsonPropertyName("weathers")] List<string> Weathers,
            [property: JsonPropertyName("mini_boss")] bool MiniBoss);

        /// <summary>
        /// Record that contains MonsterLocation json data.
        /// A monster could be scoutable from multiple different locations in the game.
        /// </summary>
        /// <param name="MonsterId"></param>
        /// <param name="Monster"></param>
        /// <param name="MonsterIdentifier"></param>
        /// <param name="Locations"></param>
        public sealed record MonsterLocationJson(
            [property: JsonPropertyName("monster_id")] int MonsterId,
            [property: JsonPropertyName("monster")] string Monster,
            [property: JsonPropertyName("monster_identifier")] string MonsterIdentifier,
            [property: JsonPropertyName("locations")] List<LocationJson> Locations);

        /// <summary>
        /// Method for deserializing MonsterLocation json data.
        /// </summary>
        /// <returns></returns>
        public static List<MonsterLocationJson> GetMonsterLocationsJson() => JsonSerializer.Deserialize<List<MonsterLocationJson>>(MonsterLocationsJsonString) ?? [];

        /// <summary>
        /// Record that contains the raw deserialized Syntheses json data.
        /// </summary>
        /// <param name="Result"></param>
        /// <param name="Parent1"></param>
        /// <param name="Parent2"></param>
        /// <param name="GrandParent1A"></param>
        /// <param name="GrandParent1B"></param>
        /// <param name="GrandParent2A"></param>
        /// <param name="GrandParent2B"></param>
        public sealed record SynthesisRawJson(string Result, string? Parent1, string? Parent2, string? GrandParent1A, string? GrandParent1B, string? GrandParent2A, string? GrandParent2B);

        // Method for deserializing the raw Syntheses json data.
        public static List<SynthesisRawJson> GetSynthesesRawJson() => JsonSerializer.Deserialize<List<SynthesisRawJson>>(SynthesesJsonString) ?? [];

        /// <summary>
        /// Record that splits the raw deserialized json data into recipes involving 2 monsters or 4 monsters.
        /// </summary>
        public abstract record SynthesisJson;

        /// <summary>
        /// Record for recipes that involve 2 monsters. These contain 3 of the 4 types of recipes.
        /// </summary>
        /// <param name="Result"></param>
        /// <param name="Parent1"></param>
        /// <param name="Parent2"></param>
        public sealed record ParentSynthesisJson(string Result, string Parent1, string Parent2) : SynthesisJson;

        /// <summary>
        /// Record for recipes that involve 4 monsters. These contain the 4th type of recipe.
        /// </summary>
        /// <param name="Result"></param>
        /// <param name="Parent1"></param>
        /// <param name="Parent2"></param>
        /// <param name="Parent3"></param>
        /// <param name="Parent4"></param>
        public sealed record GrandparentSynthesisJson(string Result, string Parent1, string Parent2, string Parent3, string Parent4) : SynthesisJson;

        /// <summary>
        /// Method for the SynthesisJson data.
        /// </summary>
        /// <param name="synths"></param>
        /// <returns></returns>
        public static IEnumerable<SynthesisJson> GetSynthesesJson(this IEnumerable<SynthesisRawJson> synths)
        {
            foreach (var synth in synths)
            {
                if (!string.IsNullOrWhiteSpace(synth.Parent1) && !string.IsNullOrWhiteSpace(synth.Parent2))
                {
                    yield return new ParentSynthesisJson(synth.Result, synth.Parent1, synth.Parent2);
                }
                else if (!string.IsNullOrWhiteSpace(synth.GrandParent1A) &&
                    !string.IsNullOrWhiteSpace(synth.GrandParent1B) &&
                    !string.IsNullOrWhiteSpace(synth.GrandParent2A) &&
                    !string.IsNullOrWhiteSpace(synth.GrandParent2B))
                {
                    yield return new GrandparentSynthesisJson(synth.Result, synth.GrandParent1A, synth.GrandParent1B, synth.GrandParent2A, synth.GrandParent2B);
                }
            }
        }

        /// <summary>
        /// Helper method for getting the SynthesisJson data.
        /// </summary>
        /// <returns></returns>
        public static IEnumerable<SynthesisJson> GetSynths() => GetSynthesesRawJson().GetSynthesesJson();


        /// <summary>
        /// A record that contains all pertinent information for a Monster.
        /// IDs are 0 indexed, so values are [0 - 525] inclusive for 526 total Monsters in the game.
        /// </summary>
        /// <param name="ID"></param>
        /// <param name="Name"></param>
        /// <param name="Family"></param>
        /// <param name="Rank"></param>
        public sealed record Monster(int ID, string Name, FamilyType Family, RankType Rank);

        /// <summary>
        /// Ingredients are Monsters that are synthesized (consumed) and turned into a new monster.
        /// </summary>
        public abstract record Ingredients;

        /// <summary>
        /// This type of synthesis involves only 2 Monsters. 
        /// Parent1IsSpecial and Parent2IsSpecial determine if the parents of this Ingredients object
        /// were hardcoded in the recipe (and not from a constraint).
        /// </summary>
        public sealed record Parents : Ingredients
        {
            public Monster Parent1 { get; }
            public Monster Parent2 { get; }
            public bool Parent1IsSpecial { get; }
            public bool Parent2IsSpecial { get; }

            /// <summary>
            /// Ingredient Monsters are sorted to create canonicalized records.
            /// </summary>
            /// <param name="parent1"></param>
            /// <param name="parent2"></param>
            /// <param name="parent1IsSpecial"></param>
            /// <param name="parent2IsSpecial"></param>
            public Parents(Monster parent1, Monster parent2, bool parent1IsSpecial, bool parent2IsSpecial)
            {
                if (parent1.ID < parent2.ID)
                {
                    Parent1 = parent1;
                    Parent2 = parent2;
                    Parent1IsSpecial = parent1IsSpecial;
                    Parent2IsSpecial = parent2IsSpecial;
                }
                else
                {
                    Parent1 = parent2;
                    Parent2 = parent1;
                    Parent1IsSpecial = parent2IsSpecial;
                    Parent2IsSpecial = parent1IsSpecial;
                }
            }
        }

        /// <summary>
        /// Grandparent synthesis is a synthesis in which 4 ingredients are turned into 1.
        /// All 4 ingredients are special, because grandparent recipes never use constraints.
        /// </summary>
        public sealed record Grandparents : Ingredients
        {
            public Monster Grandparent1 { get; }
            public Monster Grandparent2 { get; }
            public Monster Grandparent3 { get; }
            public Monster Grandparent4 { get; }

            /// <summary>
            /// Ingredient monsters are also sorted to canconicalize.
            /// </summary>
            /// <param name="grandparent1"></param>
            /// <param name="grandparent2"></param>
            /// <param name="grandparent3"></param>
            /// <param name="grandparent4"></param>
            public Grandparents(Monster grandparent1, Monster grandparent2, Monster grandparent3, Monster grandparent4)
            {
                if (grandparent1.ID > grandparent2.ID)
                {
                    (grandparent1, grandparent2) = (grandparent2, grandparent1);
                }
                if (grandparent3.ID > grandparent4.ID)
                {
                    (grandparent3, grandparent4) = (grandparent4, grandparent3);
                }
                if (grandparent1.ID > grandparent3.ID)
                {
                    (grandparent1, grandparent3) = (grandparent3, grandparent1);
                }
                if (grandparent2.ID > grandparent4.ID)
                {
                    (grandparent2, grandparent4) = (grandparent4, grandparent2);
                }
                if (grandparent2.ID > grandparent3.ID)
                {
                    (grandparent2, grandparent3) = (grandparent3, grandparent2);
                }

                Grandparent1 = grandparent1;
                Grandparent2 = grandparent2;
                Grandparent3 = grandparent3;
                Grandparent4 = grandparent4;
            }
        }

        /// <summary>
        /// A synthesis combines ingredient Monsters to create a result Monster.
        /// </summary>
        /// <param name="ID"></param>
        /// <param name="Ingredients"></param>
        /// <param name="Result"></param>
        public sealed record Synthesis(int ID, Ingredients Ingredients, Monster Result)
        {
            public Synthesis(Ingredients Ingredients, Monster Result) : this(0, Ingredients, Result) { }
        }

        /// <summary>
        /// This record contains all of the pre-computed and cached data, meant to be used by the Solver.
        /// The data is created once and re-used many times.
        /// </summary>
        /// <param name="MonsterIdToMonster"></param>
        /// <param name="MonsterNameToMonster"></param>
        /// <param name="SynthIdToSynth"></param>
        /// <param name="ResultMonsterIdToSynths"></param>
        /// <param name="IngredientMonsterIdToSynths"></param>
        /// <param name="ResultMonsterIdToAllIngredients"></param>
        /// <param name="ResultMonsterIdToAllAncestors"></param>
        /// <param name="LocationProgressIdtoScoutableMonsters"></param>
        /// <param name="LocationProgressIdToEggOnlyMonsters"></param>
        /// <param name="SpeciallyObtainedMonsters"></param>
        public sealed record GameData(
            // Array of size 526.
            // Given the Monster's ID, find its record.
            Monster[] MonsterIdToMonster,

            // Dictionary of size 526.
            // Given the Monster's name, find its record.
            Dictionary<string, Monster> MonsterNameToMonster,

            // Array of size 166307.
            // Given the Synthesis's ID, find its record.
            Synthesis[] SynthIdToSynth,

            // Array of size 526.
            // Given the Monster's ID, find all syntheses that produce Monster.
            // i.e. King Slime => ((Behemoth Slime, Behemoth Slime), King Slime)
            HashSet<Synthesis>[] ResultMonsterIdToSynths,

            // Array of size 526.
            // Given the Monster's ID, find all syntheses that consume Monster.
            // i.e. Behemoth Slime => ((Behemoth Slime, Behemoth Slime), King Slime)
            HashSet<Synthesis>[] IngredientMonsterIdToSynths,

            // Array of size 526.
            // Given the Monster's ID, find the set of all monsters that result from fusions that use this ingredient.
            // This is also known as "reverse search". Only considers special ingredients, not constraint based ones.
            // i.e., Behemoth Slime => [King Slime]
            HashSet<Monster>[] SpecialIngredientMonsterIdToResultMonsters,

            // Array of size 526
            // Given the Monster's ID, returns all of its possible parents or grandparents.
            HashSet<Monster>[] ResultMonsterIdToAllIngredients,

            // Array of size 526.
            // Given the Monster's ID, returns every Monster that is part of its entire, concrete synthesis graph (aka, all of its possible ancestors).
            HashSet<Monster>[] ResultMonsterIdToAllAncestors,

            // Array of size 35.
            // Given the LocationProgress ID, returns all Monsters that can be scouted at that point in the game.
            HashSet<Monster>[] LocationProgressIdtoScoutableMonsters,

            // Array of size 35.
            // Given the LocationProgress ID, returns all Monsters that can only be acquired from eggs at that point in the game.
            HashSet<Monster>[] LocationProgressIdToEggOnlyMonsters,

            // Set of all Monsters that are not obtained through scouting, synthesizing, or eggs.
            HashSet<Monster> SpeciallyObtainedMonsters);

        /// <summary>
        /// Takes the raw MonsterJson records and turns them into the final Monster records.
        /// </summary>
        /// <param name="monstersJson"></param>
        /// <returns></returns>
        public static IEnumerable<Monster> ToMonsters(this IEnumerable<MonsterJson> monstersJson)
        {
            foreach (var monsterJson in monstersJson)
            {
                if (monsterJson.Number is int monsterId)
                {
                    FamilyType family = (FamilyType)monsterJson.FamilyId;
                    if (Enum.IsDefined(family))
                    {
                        RankType rank = (RankType)monsterJson.RankId;
                        if (Enum.IsDefined(rank))
                        {
                            yield return new(monsterId - 1, monsterJson.Name, family, rank);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Creates a fixed size array that contains all 526 Monsters in the game, indexed by their ID (which starts at 0).
        /// </summary>
        /// <param name="monstersJson"></param>
        /// <returns></returns>
        public static Monster[] CreateMonsters(this IEnumerable<MonsterJson> monstersJson) =>
            monstersJson
            .ToMonsters()
            .OrderBy(monster => monster.ID)
            .DistinctBy(monster => monster.ID)
            .ToArray();

        /// <summary>
        /// Reads the grandparent syntheses out of the json data.
        /// </summary>
        /// <param name="quadSynth"></param>
        /// <param name="monstersByName"></param>
        /// <returns></returns>
        public static Synthesis? GetGrandparentSynthesis(this GrandparentSynthesisJson quadSynth, IReadOnlyDictionary<string, Monster> monstersByName)
        {
            if (monstersByName.GetValueOrDefault(quadSynth.Parent1) is Monster parent1 &&
                monstersByName.GetValueOrDefault(quadSynth.Parent2) is Monster parent2 &&
                monstersByName.GetValueOrDefault(quadSynth.Parent3) is Monster parent3 &&
                monstersByName.GetValueOrDefault(quadSynth.Parent4) is Monster parent4 &&
                monstersByName.GetValueOrDefault(quadSynth.Result) is Monster result)
            {
                Grandparents grandparents = new(parent1, parent2, parent3, parent4);
                return new(grandparents, result);
            }
            return default;
        }

        /// <summary>
        /// Some recipes in the json records are groups of monsters (family and rank, instead of a particular monster).
        /// </summary>
        /// <returns></returns>

        [GeneratedRegex(@"\A\s*(\S+)\s+Family\s*\((\S+)\)\s*\z")]
        public static partial Regex FamilyRankRegex();

        public static (FamilyType Family, RankType Rank)? GetFamilyRank(string synthesis)
        {
            Match match = FamilyRankRegex().Match(synthesis);
            if (match.Success &&
                match.Groups.Count == 3 &&
                Enum.TryParse(match.Groups[1].Value, out FamilyType family) &&
                Enum.TryParse(match.Groups[2].Value, out RankType rank))
            {
                return (family, rank);
            }
            return default;
        }

        /// <summary>
        /// Returns all monsters that match a family, and are of a certain rank or below.
        /// </summary>
        /// <param name="allMonsters"></param>
        /// <param name="family"></param>
        /// <param name="rank"></param>
        /// <returns></returns>
        public static IEnumerable<Monster> GetMatches(this IEnumerable<Monster> allMonsters, FamilyType family, RankType rank) =>
            allMonsters.Where(monster => family == monster.Family && monster.Rank <= rank);

        /// <summary>
        /// Returns all combinations of monsters from 2 families, where either monster is of a certain rank, and the other is that rank or lower.
        /// </summary>
        /// <param name="allMonsters"></param>
        /// <param name="family1"></param>
        /// <param name="family2"></param>
        /// <param name="rank"></param>
        /// <returns></returns>
        public static IEnumerable<Parents> GetMatches(this IEnumerable<Monster> allMonsters, FamilyType family1, FamilyType family2, RankType rank)
        {
            foreach (Monster monster1 in allMonsters)
            {
                if (monster1.Family == family1)
                {
                    foreach (Monster monster2 in allMonsters)
                    {
                        if (monster2.Family == family2)
                        {
                            if ((monster1.Rank == rank && monster2.Rank <= rank) || (monster1.Rank <= rank && monster2.Rank == rank))
                            {
                                // Both parents are not special, as they are generated from a constraint involving family and rank.
                                yield return new Parents(monster1, monster2, false, false);
                            }
                        }
                    }
                }
            }
        }

        public static RankType MinRank(RankType rank1, RankType rank2) => rank1 < rank2 ? rank1 : rank2;

        public abstract record ParentIngredientType;
        public sealed record FamilyRankConstraint(FamilyType Family, RankType Rank) : ParentIngredientType;
        public sealed record BreedConstraint(Monster Monster) : ParentIngredientType;

        public static ParentIngredientType? GetParentConstraintType(string parentName, IReadOnlyDictionary<string, Monster> monstersByName)
        {
            if (monstersByName.GetValueOrDefault(parentName) is Monster monster)
            {
                return new BreedConstraint(monster);
            }
            else if (GetFamilyRank(parentName) is (FamilyType family, RankType rank))
            {
                return new FamilyRankConstraint(family, rank);
            }
            else
            {
                return default;
            }
        }

        public abstract record ParentRecipeType;
        public sealed record BreedConstrained(Monster Monster1, Monster Monster2) : ParentRecipeType;
        public sealed record BreedAndFamilyConstrained(Monster Monster, FamilyType Family, RankType Rank) : ParentRecipeType;
        public sealed record FamilyConstrained(FamilyType Family1, FamilyType Family2, RankType Rank) : ParentRecipeType;

        public static ParentRecipeType? GetParentRecipeType(ParentIngredientType? ingredient1, ParentIngredientType? ingredient2) => (ingredient1, ingredient2) switch
        {
            (BreedConstraint(Monster Monster1), BreedConstraint(Monster Monster2)) => new BreedConstrained(Monster1, Monster2),
            (BreedConstraint(Monster Monster), FamilyRankConstraint(FamilyType Family, RankType Rank)) => new BreedAndFamilyConstrained(Monster, Family, Rank),
            (FamilyRankConstraint(FamilyType Family, RankType Rank), BreedConstraint(Monster Monster)) => new BreedAndFamilyConstrained(Monster, Family, Rank),
            (FamilyRankConstraint(FamilyType Family1, RankType Rank1), FamilyRankConstraint(FamilyType Family2, RankType Rank2)) => new FamilyConstrained(Family1, Family2, MinRank(Rank1, Rank2)),
            _ => null
        };


        /// <summary>
        /// Given the recipes from the json, canonicalizes them to pairs of concrete monsters.
        /// Recipes in the json have this form:
        /// Some monster * some monster
        /// Some monster * any monster from some Family
        /// Any monster from some family * any monster from some other family, where either one has a certain rank
        /// All of these are flattened to: some monster * some monster.
        /// </summary>
        /// <param name="parentFusionJson"></param>
        /// <param name="monstersByName"></param>
        /// <returns></returns>
        public static IEnumerable<Synthesis> GetAllParentSyntheses(this ParentSynthesisJson parentFusionJson, IReadOnlyDictionary<string, Monster> monstersByName)
        {
            if (monstersByName.GetValueOrDefault(parentFusionJson.Result) is Monster result)
            {
                ParentIngredientType? parentIngredientType1 = GetParentConstraintType(parentFusionJson.Parent1, monstersByName);
                ParentIngredientType? parentIngredientType2 = GetParentConstraintType(parentFusionJson.Parent2, monstersByName);
                ParentRecipeType? parentRecipeType = GetParentRecipeType(parentIngredientType1, parentIngredientType2);

                if (parentRecipeType is BreedConstrained(Monster Monster1, Monster Monster2))
                {
                    yield return new Synthesis(new Parents(Monster1, Monster2, true, true), result);
                }
                else if (parentRecipeType is BreedAndFamilyConstrained(Monster Monster, FamilyType Family, RankType Rank1))
                {
                    foreach (Monster familyRankMatch in monstersByName.Values.GetMatches(Family, MinRank(Rank1, Monster.Rank)))
                    {
                        yield return new Synthesis(new Parents(Monster, familyRankMatch, true, false), result);
                    }
                }
                else if (parentRecipeType is FamilyConstrained(FamilyType Family1, FamilyType Family2, RankType Rank2))
                {
                    foreach (Parents parents in monstersByName.Values.GetMatches(Family1, Family2, Rank2))
                    {
                        yield return new Synthesis(parents, result);
                    }
                }
            }
        }

        /// <summary>
        /// Gets all Syntheses (Parent and Grandparent) from the json data.
        /// </summary>
        /// <param name="syntheses"></param>
        /// <param name="monstersByName"></param>
        /// <returns></returns>
        public static IEnumerable<Synthesis> CreateAllSyntheses(this IEnumerable<SynthesisJson> syntheses, IReadOnlyDictionary<string, Monster> monstersByName)
        {
            foreach (SynthesisJson synth in syntheses)
            {
                if (synth is ParentSynthesisJson parentSynth)
                {
                    foreach (Synthesis parentFusion in parentSynth.GetAllParentSyntheses(monstersByName))
                    {
                        yield return parentFusion;
                    }
                }
                else if (synth is GrandparentSynthesisJson quadSynth &&
                    quadSynth.GetGrandparentSynthesis(monstersByName) is Synthesis grandparentSynthesis)
                {
                    yield return grandparentSynthesis;
                }
            }
        }

        /// <summary>
        /// Remove any syntheses where the result is also in the ingredients.
        /// </summary>
        /// <param name="synth"></param>
        /// <returns></returns>
        public static bool PruneRedundant(Synthesis synth) => synth.GetIngredients().All(monster => monster != synth.Result);

        /// <summary>
        /// Some Syntheses are duplicated, with the duplicates differing only in their special ingredient flags.
        /// This method removes duplicate syntheses, by keeping special syntheses if they duplicate non-special ones.
        /// </summary>
        /// <param name="synths"></param>
        /// <returns></returns>
        public static HashSet<Synthesis> PruneDuplicateSpecialSyntheses(this IEnumerable<Synthesis> synths)
        {
            HashSet<Synthesis> synthSets = synths.ToHashSet();
            foreach (Synthesis synth in synths)
            {
                if (synth.Ingredients is Parents parents)
                {
                    if (parents.Parent1IsSpecial && parents.Parent2IsSpecial)
                    {
                        synthSets.Remove(synth with { Ingredients = new Parents(parents.Parent1, parents.Parent2, true, false) });
                        synthSets.Remove(synth with { Ingredients = new Parents(parents.Parent1, parents.Parent2, false, true) });
                    }
                    if (parents.Parent1IsSpecial || parents.Parent2IsSpecial)
                    {
                        synthSets.Remove(synth with { Ingredients = new Parents(parents.Parent1, parents.Parent2, false, false) });
                    }
                }
            }
            return synthSets;
        }

        /// <summary>
        /// Creates a fixed size array of empty sets.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="count"></param>
        /// <returns></returns>
        public static HashSet<T>[] CreateEmptySets<T>(int count) => Enumerable.Repeat(() => new HashSet<T>(), count).Select(factory => factory()).ToArray();

        /// <summary>
        /// Creates an array that, when indexed by a Monster's ID, returns the set of all syntheses in which the monster is a result.
        /// </summary>
        /// <param name="allSynths"></param>
        /// <param name="monsterCount"></param>
        /// <returns></returns>
        public static HashSet<Synthesis>[] GetSynthsByResult(this IEnumerable<Synthesis> allSynths, int monsterCount)
        {
            HashSet<Synthesis>[] synthSets = CreateEmptySets<Synthesis>(monsterCount);
            foreach (Synthesis synth in allSynths)
            {
                synthSets[synth.Result.ID].Add(synth);
            }
            return synthSets;
        }

        /// <summary>
        /// Creates an array that, when indexed by a Monster's ID, returns the set of all syntheses in which the monster is an ingredient.
        /// </summary>
        /// <param name="allSynths"></param>
        /// <param name="monsterCount"></param>
        /// <returns></returns>
        public static HashSet<Synthesis>[] GetSynthsByParent(this IEnumerable<Synthesis> allSynths, int monsterCount)
        {
            HashSet<Synthesis>[] synthSets = CreateEmptySets<Synthesis>(monsterCount);
            foreach (Synthesis synth in allSynths)
            {
                foreach (Monster monster in GetIngredients(synth))
                {
                    synthSets[monster.ID].Add(synth);
                }
            }
            return synthSets;
        }

        /// <summary>
        /// Given an ingredient monster's ID, return the set of result monsters from all special fusions that use the ingredient.
        /// </summary>
        /// <param name="synths"></param>
        /// <param name="monsterCount"></param>
        /// <returns></returns>
        public static HashSet<Monster>[] GetResultsBySpecialIngredient(this IEnumerable<Synthesis> synths, int monsterCount)
        {
            HashSet<Monster>[] monsterSets = CreateEmptySets<Monster>(monsterCount);
            foreach (Synthesis synth in synths)
            {
                if (synth.Ingredients is Grandparents grandparents)
                {
                    monsterSets[grandparents.Grandparent1.ID].Add(synth.Result);
                    monsterSets[grandparents.Grandparent2.ID].Add(synth.Result);
                    monsterSets[grandparents.Grandparent3.ID].Add(synth.Result);
                    monsterSets[grandparents.Grandparent4.ID].Add(synth.Result);
                }
                else if (synth.Ingredients is Parents parents)
                {
                    if (parents.Parent1IsSpecial)
                    {
                        monsterSets[parents.Parent1.ID].Add(synth.Result);
                    }
                    if (parents.Parent2IsSpecial)
                    {
                        monsterSets[parents.Parent2.ID].Add(synth.Result);
                    }
                }
            }
            return monsterSets;
        }

        /// <summary>
        /// Takes the ingredients of a synthesis and flattens them into an IEnumerable.
        /// </summary>
        /// <param name="synthesis"></param>
        /// <returns></returns>
        public static IEnumerable<Monster> GetIngredients(this Synthesis synthesis)
        {
            if (synthesis.Ingredients is Parents parents)
            {
                yield return parents.Parent1;
                yield return parents.Parent2;
            }
            else if (synthesis.Ingredients is Grandparents grandparents)
            {
                yield return grandparents.Grandparent1;
                yield return grandparents.Grandparent2;
                yield return grandparents.Grandparent3;
                yield return grandparents.Grandparent4;
            }
        }

        /// <summary>
        /// Takes an IEnumerable of Syntheses, and returns a set of all the ingredients from all the Syntheses.
        /// </summary>
        /// <param name="syntheses"></param>
        /// <returns></returns>
        public static HashSet<Monster> FlattenSyntheses(IEnumerable<Synthesis> syntheses) => syntheses.SelectMany(GetIngredients).ToHashSet();

        /// <summary>
        /// Creates the set of all monsters that are in a Monster's fusion graph.
        /// </summary>
        /// <param name="resultMonsterIdToAllIngredients"></param>
        /// <param name="monster"></param>
        /// <returns></returns>
        public static HashSet<Monster> GetAllAncestorMonsters(IReadOnlyList<HashSet<Monster>> resultMonsterIdToAllIngredients, Monster monster)
        {
            HashSet<Monster> ancestorMonsters = [monster];
            Queue<Monster> queue = [];
            queue.Enqueue(monster);
            while (queue.TryDequeue(out Monster? currentMonster))
            {
                foreach (Monster ingredient in resultMonsterIdToAllIngredients[currentMonster.ID])
                {
                    if (ancestorMonsters.Add(ingredient))
                    {
                        queue.Enqueue(ingredient);
                    }
                }
            }
            return ancestorMonsters;
        }

        /// <summary>
        /// Returns all monsters that can be scouted in each area.
        /// </summary>
        /// <param name="monstersByName"></param>
        /// <param name="locationProgressionsJson"></param>
        /// <param name="monsterLocationsJson"></param>
        /// <returns></returns>
        public static HashSet<Monster>[] GetMonstersPerLocation(Dictionary<string, Monster> monstersByName, IEnumerable<LocationProgression> locationProgressionsJson, IEnumerable<MonsterLocationJson> monsterLocationsJson)
        {
            Dictionary<string, LocationProgression> locationsByName = locationProgressionsJson.ToDictionary(location => location.Location);
            Dictionary<LocationProgression, HashSet<Monster>> monstersByLocation = locationProgressionsJson.ToDictionary(key => key, val => new HashSet<Monster>());

            foreach (MonsterLocationJson monsterLocationJson in monsterLocationsJson)
            {
                if (monstersByName.TryGetValue(monsterLocationJson.Monster, out Monster? monster))
                {
                    foreach (LocationJson locationJson in monsterLocationJson.Locations)
                    {
                        if (locationsByName.TryGetValue(locationJson.Location, out LocationProgression? locationProgression))
                        {
                            if (monstersByLocation.TryGetValue(locationProgression, out HashSet<Monster>? monsters))
                            {
                                monsters.Add(monster);
                            }
                        }
                    }
                }
            }

            return monstersByLocation.OrderBy(tuple => tuple.Key.UnlockOrder).Select(tuple => tuple.Value).ToArray();
        }

        /// <summary>
        /// Applies each set to the one prior, to mirror how unlocking new areas in the games adds more monsters that can be acquired on top of ones from prior areas.
        /// </summary>
        /// <param name="monsterSets"></param>
        /// <returns></returns>
        public static HashSet<Monster>[] UnionSets(this IEnumerable<HashSet<Monster>> monsterSets)
        {
            List<HashSet<Monster>> unionedSets = [];
            foreach (HashSet<Monster> monsterSet in monsterSets)
            {
                HashSet<Monster> latestSet = new(unionedSets.LastOrDefault([]));
                latestSet.UnionWith(monsterSet);
                unionedSets.Add(latestSet);
            }
            return unionedSets.ToArray();
        }

        /// <summary>
        /// These are Monsters that cannot be scouted or synthesized.
        /// This means they either come from eggs only or are acquired in a special way.
        /// </summary>
        /// <param name="monstersById"></param>
        /// <param name="scoutableMonsters"></param>
        /// <param name="synthsByResult"></param>
        /// <returns></returns>
        public static HashSet<Monster> GetSpecialMonsters(Monster[] monstersById, HashSet<Monster> scoutableMonsters, HashSet<Monster> synthesizableMonsters) =>
            monstersById
            .Where(monster => !scoutableMonsters.Contains(monster))
            .Where(monster => !synthesizableMonsters.Contains(monster))
            .ToHashSet();

        /// <summary>
        /// Gets the egg only monsters that are unlocked in each area in the game.
        /// </summary>
        /// <param name="special"></param>
        /// <param name="locationProgressionsJson"></param>
        /// <param name="monstersJson"></param>
        /// <param name="eggTypes"></param>
        /// <param name="eggGradeUnlocks"></param>
        /// <returns></returns>
        public static HashSet<Monster>[] GetEggOnlyPerLocation(
            HashSet<Monster> special,
            IEnumerable<LocationProgression> locationProgressionsJson,
            IEnumerable<MonsterJson> monstersJson,
            IEnumerable<EggTypeJson> eggTypes,
            IEnumerable<EggGradeUnlockJson> eggGradeUnlocks)
        {
            Dictionary<string, LocationProgression> locationsByName = locationProgressionsJson.ToDictionary(location => location.Location);
            Dictionary<LocationProgression, HashSet<Monster>> monstersByLocation = locationProgressionsJson.ToDictionary(key => key, val => new HashSet<Monster>());

            Dictionary<string, int> monsterNameToEggTypeId = monstersJson.Where(monster => monster.EggTypeId != null).ToDictionary(key => key.Name, val => val.EggTypeId!.Value);
            Dictionary<int, string> eggTypeIdToEggGrade = eggTypes.ToDictionary(key => key.EggTypeId, val => val.Name);
            Dictionary<string, string> eggGradeToLocationName = eggGradeUnlocks.ToDictionary(key => key.Grade, val => val.UnlockLocation);

            foreach (Monster monster in special)
            {
                if (monsterNameToEggTypeId.TryGetValue(monster.Name, out int eggTypeId) &&
                    eggTypeIdToEggGrade.TryGetValue(eggTypeId, out string? eggGrade) &&
                    eggGradeToLocationName.TryGetValue(eggGrade, out string? locationName) &&
                    locationsByName.TryGetValue(locationName, out LocationProgression? locationProgression) &&
                    monstersByLocation.TryGetValue(locationProgression, out HashSet<Monster>? monsterSet))
                {
                    monsterSet.Add(monster);
                }
            }

            return monstersByLocation.OrderBy(tuple => tuple.Key.UnlockOrder).Select(tuple => tuple.Value).ToArray();
        }

        /// <summary>
        /// Gets monsters that cannot be obtained from synthing, scouting or eggs.
        /// </summary>
        /// <param name="special"></param>
        /// <param name="eggOnlyMonsters"></param>
        /// <returns></returns>
        public static HashSet<Monster> GetSpeciallyObtainedMonsters(HashSet<Monster> special, HashSet<Monster>[] eggOnlyMonsters)
        {
            return special.Except(eggOnlyMonsters.Last()).ToHashSet();
        }

        /// <summary>
        /// Filter out Syntheses in which the ingredients belong to some set. Does not filter if the filter removes everything.
        /// </summary>
        /// <param name="synths"></param>
        /// <param name="filters"></param>
        /// <returns></returns>
        public static IEnumerable<Synthesis> FilterSynths(this IEnumerable<Synthesis> synths, HashSet<Monster> filters)
        {
            IEnumerable<Synthesis> filteredSynths = synths.Where(synth => synth.GetIngredients().All(monster => !filters.Contains(monster)));
            return filteredSynths.Any() ? filteredSynths : synths;
        }

        /// <summary>
        /// Removes syntheses that contain egg only or special obtain monsters as ingredients.
        /// Does not remove syntheses for monsters that can only be synthesized with egg only or special obtain monsters as ingredients.
        /// </summary>
        /// <param name="synths"></param>
        /// <param name="eggOnlyMonsters"></param>
        /// <param name="specialMonsters"></param>
        /// <returns></returns>
        public static HashSet<Synthesis> RemoveRedundantSpecialSynths(this IEnumerable<Synthesis> synths, HashSet<Monster> eggOnlyMonsters, HashSet<Monster> specialMonsters)
        {
            Dictionary<Monster, HashSet<Synthesis>> synthsByResult = synths.GroupBy(key => key.Result).ToDictionary(group => group.Key, group => group.ToHashSet());
            return synthsByResult.SelectMany(pair => pair.Value.FilterSynths(specialMonsters).FilterSynths(eggOnlyMonsters)).ToHashSet();
        }

        /// <summary>
        /// Creates a pre-computed cache of data meant to be created once and used to optimize the Solver.
        /// </summary>
        /// <param name="monsterLocationsJson"></param>
        /// <param name="synthesesJson"></param>
        /// <param name="monstersJson"></param>
        /// <param name="locationProgressionsJson"></param>
        /// <param name="eggTypesJson"></param>
        /// <param name="eggGradeUnlocksJson"></param>
        /// <returns></returns>
        public static GameData GetGameData(
            IEnumerable<MonsterLocationJson> monsterLocationsJson,
            IEnumerable<SynthesisJson> synthesesJson,
            IEnumerable<MonsterJson> monstersJson,
            IEnumerable<LocationProgression> locationProgressionsJson,
            IEnumerable<EggTypeJson> eggTypesJson,
            IEnumerable<EggGradeUnlockJson> eggGradeUnlocksJson)
        {
            Monster[] monsterIdToMonster = monstersJson.CreateMonsters();
            Dictionary<string, Monster> monsterNameToMonster = monsterIdToMonster.ToDictionary(monster => monster.Name);
            HashSet<Monster>[] locationProgressIdToScoutableMonsters = GetMonstersPerLocation(monsterNameToMonster, locationProgressionsJson, monsterLocationsJson).UnionSets();

            Synthesis[] synthsBeforePruningSpecials = synthesesJson.CreateAllSyntheses(monsterNameToMonster).Distinct().Where(PruneRedundant).PruneDuplicateSpecialSyntheses().ToArray();
            HashSet<Monster> synthesisableMonsters = synthsBeforePruningSpecials.Select(synth => synth.Result).ToHashSet();
            HashSet<Monster> specialMonsters = GetSpecialMonsters(monsterIdToMonster, locationProgressIdToScoutableMonsters.Last(), synthesisableMonsters);
            HashSet<Monster>[] locationProgressIdToEggOnlyMonsters = GetEggOnlyPerLocation(specialMonsters, locationProgressionsJson, monstersJson, eggTypesJson, eggGradeUnlocksJson).UnionSets();
            HashSet<Monster> speciallyObtainedMonsters = GetSpeciallyObtainedMonsters(specialMonsters, locationProgressIdToEggOnlyMonsters);

            Synthesis[] synthIdToSynth = synthsBeforePruningSpecials.RemoveRedundantSpecialSynths(locationProgressIdToEggOnlyMonsters.Last(), speciallyObtainedMonsters).Select((synth, id) => synth with { ID = id }).ToArray();
            HashSet<Synthesis>[] resultMonsterIdToSynths = synthIdToSynth.GetSynthsByResult(monsterIdToMonster.Length);
            HashSet<Synthesis>[] ingredientMonsterIdToSynths = synthIdToSynth.GetSynthsByParent(monsterIdToMonster.Length);
            HashSet<Monster>[] specialIngredientMonsterIdToResultMonsters = synthIdToSynth.GetResultsBySpecialIngredient(monsterIdToMonster.Length);

            HashSet<Monster>[] resultMonsterIdToAllIngredients = resultMonsterIdToSynths.Select(FlattenSyntheses).ToArray();
            HashSet<Monster>[] resultMonsterIdToAllAncestors = monsterIdToMonster.Select(monster => GetAllAncestorMonsters(resultMonsterIdToAllIngredients, monster)).ToArray();

            return new GameData(
                monsterIdToMonster,
                monsterNameToMonster,
                synthIdToSynth,
                resultMonsterIdToSynths,
                ingredientMonsterIdToSynths,
                specialIngredientMonsterIdToResultMonsters,
                resultMonsterIdToAllIngredients,
                resultMonsterIdToAllAncestors,
                locationProgressIdToScoutableMonsters,
                locationProgressIdToEggOnlyMonsters,
                speciallyObtainedMonsters);
        }

        /// <summary>
        /// Helper method that creates GameData from the json sources.
        /// </summary>
        /// <returns></returns>
        public static GameData GetGameData() => GetGameData(
                GetMonsterLocationsJson(),
                GetSynths(),
                GetMonstersJson(),
                GetLocationProgressionsJson(),
                GetEggTypesJson(),
                GetEggGradeUnlocksJson());

        /// <summary>
        /// Helper method that turns a Dictionary containing just monster names, into a proper inventory (Dictionary<Monster, int>).
        /// </summary>
        /// <param name="monstersByName"></param>
        /// <param name="nameInventory"></param>
        /// <returns></returns>
        public static Dictionary<Monster, int> InventoryFromNames(this Dictionary<string, Monster> monstersByName, Dictionary<string, int> nameInventory)
        {
            Dictionary<Monster, int> inventory = [];
            foreach ((string name, int count) in nameInventory)
            {
                if (monstersByName.TryGetValue(name, out Monster? monster))
                {
                    inventory[monster] = count;
                }
            }
            return inventory;
        }

        /// <summary>
        /// Counts how many of each ingredient is required for a Synthesis.
        /// </summary>
        /// <param name="synth"></param>
        /// <returns></returns>
        public static Dictionary<Monster, int> IngredientCounts(this Synthesis synth) => synth.GetIngredients().GroupBy(monster => monster).ToDictionary(group => group.Key, group => group.Count());

        public enum AcquireType
        {
            /// <summary>
            /// This is an action in which a player scouts one Monster. The Monster is added to the player's Inventory.
            /// The more copies of a certain Monster the player has in their inventory, the harder it gets to scout more copies of that Monster.
            /// </summary>
            Scout,

            /// <summary>
            /// This is an action in which a player searches for an egg that contains a Monster.
            /// This should only ever be used for Monsters that are required as Ingredients for Syntheses, but could only be acquired from eggs, and from no other method.
            /// Example Monster: Ethereal Serpent. Cannot be synthesized (no recipe), and cannot be scouted (no location). But is in eggs.
            /// </summary>
            Egg,

            /// <summary>
            /// This is an action in which a player does something special to obtain a monster.
            /// Fuzzy is the only monster that is obtained this way.
            /// This is basically a catch-all for any monster that cannot be obtained from scouting, fusion, or eggs, at any point in the game.
            /// </summary>
            Special
        }

        /// <summary>
        /// An in game action.
        /// </summary>
        public abstract record GameAction;

        /// <summary>
        /// This is an action in which the player acquires a monster through some method.
        /// </summary>
        /// <param name="Monster"></param>
        /// <param name="AcquireType"></param>
        public sealed record AcquireAction(Monster Monster, AcquireType AcquireType) : GameAction;

        /// <summary>
        /// This is an action in which a player synthesizes either 2 or 4 Ingredient Monsters to create a new Result Monster.
        /// The ingredients are consumed from the Inventory and the Result is added to the Inventory.
        /// </summary>
        /// <param name="Synthesis"></param>
        public sealed record SynthAction(Synthesis Synthesis) : GameAction;

        /// <summary>
        /// Given the GameData record, an inventory, a target monster and the current progress level,
        /// returns the shortest possible list of actions that the player would have to do to create the target monster, in the exact order that the player would have to do them.
        /// The actions should be ordered such that SynthActions are done as early as possible. This is because scouting the same Monster gets harder in the game, the more copies of that Monster the player already has in their inventory.
        /// If the targetMonster is already in the inventory, returns an empty list.
        /// If the targetMonster cannot be created at the current progressLevel, also returns an empty list. 
        /// An example of this: Metal King Slime cannot be made at the start of the game, as Metal Slimes cannot be scouted at progressLevel 0. However, Metal Slimes can be scouted at later progressLevels.
        /// </summary>
        /// <param name="gameData">A record containing pre-computed data structures designed to make this Solve method fast.</param>
        /// <param name="inventory">Contains the monsters the player currently has. I.e. 2 King Slimes, 1 Slime, 3 Platypunks</param>
        /// <param name="targetMonster">Contains the monster the player wants to add to their inventory. I.e., Zoma</param>
        /// <param name="progressLevel">Contains an int between 0 and 34 inclusive, that represents the current progress level in the game.</param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        public static List<GameAction> Solve(GameData gameData, Dictionary<Monster, int> inventory, Monster targetMonster, int progressLevel)
        {
            progressLevel = Math.Clamp(progressLevel, 0, 34);
            HashSet<Monster> scoutableMonsters = gameData.LocationProgressIdtoScoutableMonsters[progressLevel];
            HashSet<Monster> eggOnlyMonsters = gameData.LocationProgressIdToEggOnlyMonsters[progressLevel];
            HashSet<Monster> specialObtainMonsters = gameData.SpeciallyObtainedMonsters;

            // Implement this.

            throw new NotImplementedException();
        }
    }
}
