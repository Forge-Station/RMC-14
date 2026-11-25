# CF Recycler Workbench - Test Scenario

## Prerequisites

1. Start the game in sandbox mode
2. Enable admin commands
3. Spawn the test spawner: `spawn CFTestRecyclerSpawner`

This will spawn:
- Recycler workbenches at (0,0) and (0,2)
- All test items nearby

---

## Test Entity IDs

### Workbenches
| ID | Description |
|----|-------------|
| `CFTestRecyclerWorkbench` | Fast recycler (0.2s per item, 2x speed) |
| `CFTestRecyclerWorkbenchSlow` | Slow recycler (2s per item, 0.5x speed) |

### Basic Recyclables
| ID | Outputs |
|----|---------|
| `CFTestRecyclableScrapMetal` | 2x SheetSteel1 (100%) |
| `CFTestRecyclableScrapPlastic` | 1x SheetPlastic1 (100%) |
| `CFTestRecyclableScrapGlass` | 1x SheetGlass1 (100%) |

### Multi-Output Items
| ID | Outputs |
|----|---------|
| `CFTestRecyclableMultiOutput` | 2x Steel (100%), 1x Plastic (100%), 1x Glass (50%) |
| `CFTestRecyclableComplex` | 3x Steel (100%), 2x Plastic (80%), 2x Glass (60%), 5x Cable (40%) |

### Chance-Based Items
| ID | Outputs |
|----|---------|
| `CFTestRecyclableGuaranteed` | 5x SheetSteel1 (100%) |
| `CFTestRecyclableLowChance` | 4x SheetGlass1 (25% each) |
| `CFTestRecyclableZeroChance` | 10x SheetSteel1 (0%) |

### Stack Test
| ID | Description |
|----|-------------|
| `CFTestRecyclableStack` | Stackable item, 1x Steel per stack unit |

### Negative Test
| ID | Description |
|----|-------------|
| `CFTestNotRecyclable` | Item WITHOUT CFRecyclable component |

---

## Test Scenarios

### 1. Basic Recycling

#### 1.1 Single Item Recycling
**Steps:**
1. Open `CFTestRecyclerWorkbench` (click on it)
2. Pick up `CFTestRecyclableScrapMetal`
3. Click "Insert held" button
4. Verify: Item appears in Input column
5. Verify: Estimated Output shows "Steel: 2"
6. Click "Recycle All" button
7. Wait for DoAfter to complete

**Expected Result:**
- Input column becomes empty
- Output column shows "Steel x2"
- 2x SheetSteel1 in output container

#### 1.2 Multiple Items Recycling
**Steps:**
1. Insert `CFTestRecyclableScrapMetal`
2. Insert `CFTestRecyclableScrapPlastic`
3. Insert `CFTestRecyclableScrapGlass`
4. Verify Estimated Output shows all materials
5. Click "Recycle All"

**Expected Result:**
- All items processed
- Output: 2x Steel, 1x Plastic, 1x Glass

---

### 2. Estimated Output Display

#### 2.1 Guaranteed Output
**Steps:**
1. Insert `CFTestRecyclableGuaranteed`
2. Check Estimated Output column

**Expected Result:**
- Shows "Steel: 5" (no range, guaranteed)

#### 2.2 Chance-Based Output
**Steps:**
1. Insert `CFTestRecyclableLowChance`
2. Check Estimated Output column

**Expected Result:**
- Shows "Glass: 0-4 (~1)"
- Format: `{guaranteed}-{max} (~{expected})`
- Expected = 4 × 0.25 = 1.0

#### 2.3 Multi-Output with Mixed Chances
**Steps:**
1. Insert `CFTestRecyclableComplex`
2. Check Estimated Output column

**Expected Result:**
- Steel: 3 (100% guaranteed)
- Plastic: 0-2 (~1.6) (80% chance)
- Glass: 0-2 (~1.2) (60% chance)
- Cable: 0-5 (~2) (40% chance)

---

### 3. Stack Handling

#### 3.1 Single Stack
**Steps:**
1. Spawn `CFTestRecyclableStack` (default count: 5)
2. Insert into workbench
3. Check Estimated Output

**Expected Result:**
- Shows "Steel: 5" (1 per stack unit × 5 units)

#### 3.2 Multiple Stacks
**Steps:**
1. Insert 3 stacks of `CFTestRecyclableStack` (5 each = 15 total)
2. Check Estimated Output
3. Recycle All

**Expected Result:**
- Estimated: Steel: 15
- Output: 15x SheetSteel1

---

### 4. Probability Tests

#### 4.1 Zero Chance Item
**Steps:**
1. Insert `CFTestRecyclableZeroChance`
2. Check Estimated Output
3. Recycle multiple times (spawn and test 10+)

**Expected Result:**
- Estimated Output: Steel: 0 (or shows nothing)
- Never produces any output

#### 4.2 Low Chance Statistical Test
**Steps:**
1. Spawn 20x `CFTestRecyclableLowChance`
2. Insert all into workbench
3. Check Estimated Output
4. Recycle All
5. Count actual Glass output

**Expected Result:**
- Estimated: ~20 glass (80 × 25%)
- Actual: Should be around 15-25 (statistical variance)

---

### 5. Input/Output Management

#### 5.1 Remove Single Input
**Steps:**
1. Insert 3 different items
2. Click "X" button on middle item
3. Verify item removed from Input list
4. Verify Estimated Output updated
5. Verify item dropped on floor

**Expected Result:**
- Item removed from input
- Estimates recalculated
- Item entity spawned at workbench coordinates

#### 5.2 Extract All Output
**Steps:**
1. Recycle several items
2. Click "Extract All" button

**Expected Result:**
- All items dropped on workbench floor (NOT in hand)
- Output column shows "No recycled materials"

---

### 6. Negative Tests

#### 6.1 Non-Recyclable Item
**Steps:**
1. Pick up `CFTestNotRecyclable`
2. Try to insert into workbench

**Expected Result:**
- Item NOT inserted
- Item remains in hand or drops

#### 6.2 Empty Recycle Attempt
**Steps:**
1. Open empty workbench
2. Check "Recycle All" button state

**Expected Result:**
- Button is disabled (grayed out)
- CanRecycle = false when no input items

---

### 7. Concurrent Use Protection

#### 7.1 Block Insert During Recycling
**Steps:**
1. Use `CFTestRecyclerWorkbenchSlow` (slow recycling)
2. Insert item and start recycling
3. While DoAfter is active, try to insert another item (as same or different player)

**Expected Result:**
- Insert blocked
- Popup: "Recycling in progress..."

#### 7.2 Block Remove During Recycling
**Steps:**
1. Insert multiple items into slow workbench
2. Start recycling
3. While DoAfter is active, try to click "X" to remove an item

**Expected Result:**
- Remove blocked
- Item stays in input container

#### 7.3 Block Extract During Recycling
**Steps:**
1. Recycle items (have some in output)
2. Insert more items and start recycling
3. While DoAfter is active, try to Extract All

**Expected Result:**
- Extract blocked during operation

---

### 8. DoAfter Cancellation

#### 8.1 Cancel by Moving Away
**Steps:**
1. Use slow workbench
2. Insert item, start recycling
3. Walk away during DoAfter

**Expected Result:**
- DoAfter cancelled
- Item remains in input container (not consumed)
- No output produced

#### 8.2 Cancel by Closing UI
**Steps:**
1. Start recycling
2. Close the workbench window (Escape or X)

**Expected Result:**
- DoAfter cancelled
- Items preserved in input

#### 8.3 Item Count Validation
**Steps:**
1. Insert item, start recycling on slow workbench
2. Using admin tools, delete item from input container mid-recycle
3. Wait for DoAfter to complete

**Expected Result:**
- Recycle fails validation (item count mismatch)
- No output produced
- UI refreshes to show empty state

---

### 9. UI State Tests

#### 9.1 Recycle Button State During Operation
**Steps:**
1. Start recycling
2. Observe "Recycle All" button

**Expected Result:**
- Button disabled
- Button modulate = LimeGreen (ActiveColor)

#### 9.2 Button State After Completion
**Steps:**
1. Complete recycling
2. Observe button

**Expected Result:**
- Button modulate returns to White
- Button enabled if new items can be recycled

#### 9.3 Empty State Display
**Steps:**
1. Open empty workbench

**Expected Result:**
- Input: "No items to recycle"
- Estimated: "Add items to see estimates"
- Output: "No recycled materials"

---

### 10. Range Validation

#### 10.1 Remote Interaction Block
**Steps:**
1. Open workbench
2. Walk far away (>2 tiles)
3. Try to interact (insert/remove/recycle)

**Expected Result:**
- All interactions blocked
- InRangeUnobstructed check fails

---

## Checklist

### Basic Functionality
- [ ] Single item recycling works
- [ ] Multiple items recycling works
- [ ] Stack count multiplies output correctly
- [ ] Estimated output displays correctly for guaranteed items
- [ ] Estimated output displays range for chance-based items
- [ ] ExpectedCount (~X) displays correctly

### Probability System
- [ ] 100% chance always produces output
- [ ] 0% chance never produces output
- [ ] Partial chances produce statistically expected results

### Input/Output Management
- [ ] Insert held item works
- [ ] Remove single input works (drops on floor)
- [ ] Extract all works (drops on floor, NOT hand)
- [ ] Non-recyclable items rejected

### Concurrent Use Protection
- [ ] Cannot insert during recycling
- [ ] Cannot remove during recycling
- [ ] Shows "Recycling in progress..." popup
- [ ] Container events properly blocked

### DoAfter System
- [ ] DoAfter displays progress
- [ ] Cancel on move away
- [ ] Cancel on UI close
- [ ] Item count validated on completion
- [ ] No dupe exploit possible

### UI States
- [ ] Button disabled during operation
- [ ] Button color changes to green during operation
- [ ] Empty state messages display correctly
- [ ] All three columns update correctly

### Edge Cases
- [ ] Range check works
- [ ] Cannot interact from far away
- [ ] Multiple workbenches independent
- [ ] State syncs correctly on reconnect

---

## Known Test Entities Summary

```
spawn CFTestRecyclerSpawner     # Spawns everything at once

# Or spawn individually:
spawn CFTestRecyclerWorkbench
spawn CFTestRecyclerWorkbenchSlow
spawn CFTestRecyclableScrapMetal
spawn CFTestRecyclableScrapPlastic
spawn CFTestRecyclableScrapGlass
spawn CFTestRecyclableMultiOutput
spawn CFTestRecyclableComplex
spawn CFTestRecyclableGuaranteed
spawn CFTestRecyclableLowChance
spawn CFTestRecyclableZeroChance
spawn CFTestRecyclableStack
spawn CFTestNotRecyclable
```
